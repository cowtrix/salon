---
task: 20261205-0624-reviewed
address: SAL-TK-215
workflow: reviewed
steps: SAL-PL-18q
stopped: reviewed
started: 2026-12-04T19:24:04Z
ended: 2026-12-04T19:30:13Z
branch: sal/tk-215
base: 04b5481138bf576d9bfbc738e609290961343d6e
tokens: 73364
by-model: claude-opus-5-5=17052, claude-sonnet-5-5=39260
budget: 0
---

# Task 20261205-0624-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate.
>
> ## What was chosen
> The plan's document, under "Decided", the build nodes point (read only): "(1) `design.md` tells whoever writes `salon.json` to cap a command's parallel work, with `dotnet`'s `-m` as the example. (2) The queue also limits each command to the processors of its claim. (3) Nothing more. The person chose option 1: the command belongs to the project, and whether a processor limit would reduce the number of build nodes has not been tried." The choice was not to limit processors, so no code changes and no tests are wanted: the line's last sentence applies only to the other choice.
>
> ## Where
> `docs/salon/design.md`, "Sharing the machine" (~1544-1591), where claims are described (~1546-1566; claims declared in `salon.json` ~1558). `docs/salon/salon.json` (read only) shows the practice: `dotnet build -m:6`, `dotnet test -m:6`, and `-m:1` for the `process` check.
>
> ## Pitfalls
> - Say what is so: a claim decides when a command may start and, going by that section, does not limit what the command then does. If you say why capping matters or what the queue does or does not enforce, check it against the code (`ResourceQueue.cs` in `src/Salon.Engine` and whatever makes the job object) and claim nothing that was not read there.
> - That a processor limit would or would not reduce the number of build nodes has not been tried: do not say either.
> - Keep it short and in the voice of the section. Name `dotnet`'s `-m` as the example of a cap that belongs in the project's own command.
>
> DONE: the section says it, nothing else is changed, and your last message says what you checked in the code.
>
> The step's line, as the user approved it: **Say how to cap a command.** `design.md`, where "Sharing the machine" describes claims, says what the person chose for the build nodes point under "Decided". A choice to limit processors also changes the code that runs commands, with tests.
>
> This is step SAL-PL-18q of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added a short paragraph to `docs/salon/design.md`, under "Sharing the machine", after the two paragraphs on how claims are estimated and admitted:  > A claim decides when a command may start, not what it then takes: salon runs the line as written, > and sets no limit on the job it measures it by. Whoever writes `salon.json` should cap a > command's parallel work in the command itself, as `-m` does for `dotnet`: `dotnet build -m:6`.  I ticked step q with `plan_step`. There are no code or test changes, because the chosen option doesn't limit processors. I didn't run a build or tests.  **What I checked in the code, by reading it:** - **The queue:** `ResourceQueue.cs`, with `Admitted` in `ResourceBudget.cs`, only decides whether a waiting claim may be granted. Memory and processors are weighed at that point. - **The job object:** `CommandMeasure.cs` creates it, assigns the process to it and queries it. It sets no limits on it. The other job objects I found by searching are in `BrowserProcess.cs` and `Salon.Cli/ChildProcesses.cs`; I didn't open them beyond the search matches. - **Running the command:** `ToolProcess.RunShellAsync` passes the command line to `cmd.exe /d /s /c` or `/bin/sh -c` (`Processes.ShellStartInfo` in `Git.cs`). A search of `src` for processor affinity and priority settings showed nothing applied to these commands.  The paragraph makes no claim about whether a processor limit would reduce the number of build nodes, since that hasn't been tried. | 39260 | 71b13b8b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change does what step SAL-PL-18q asks. It adds one paragraph to `docs/salon/design.md` (~1568-1570), right after the paragraph on how claims are admitted. The paragraph says a claim decides when a command may start, not what it then takes. It says salon sets no limit on the job it measures the command by. It tells whoever writes `salon.json` to cap a command's parallel work in the command itself, with `dotnet`'s `-m` as the example (`dotnet build -m:6`). This matches the person's choice (option 1) under "Decided". - I checked the paragraph's claim against the code. `src/Salon.Engine/CommandMeasure.cs` `Of` calls `CreateJobObjectW` and `AssignProcessToJobObject` and nothing else. It only reads the job back through `QueryInformationJobObject`. `ToolProcess.RunShellAsync` starts the shell command and attaches the measure, with no affinity or processor-rate limit. Nothing in the engine calls `SetInformationJobObject`; only `Salon.Cli/ChildProcesses.cs` and `BrowserProcess.cs` do, and neither is the command path. So "sets no limit on the job" holds. - Small wording point, not a fault: "runs the line as written" is slightly loose. Salon does add a filter to a selected test run (`StepTools`/`PlanBranches` build the line). But it never changes a command's parallelism, which is the point being made. - The paragraph says nothing about whether a processor limit would reduce build nodes, as the brief required. Neither `salon.json` nor any code changed. Since processor limits were not chosen, no tests were wanted. - The plan tick is right: step q is ticked whole, `by SAL-TK-215`, and the step was built whole. - Not verified: whether the author's last message says what it checked in the code. I could not see that message; it is not in the diff. | 34104 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,178 tests passed

## Tool calls

- implement attempt 1: `plan_step` 1

## Files reported changed

- `docs/salon/design.md`
