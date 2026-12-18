# Server, desktop and the page

Proposals that are not built. Checked in `src/` on 2026-12-18. No plan owes them. The security
side of the server is in `security-gaps.md`.

## One engine process with an API

Proposed: the engine is a long-running process that every interface is a client of, with a local
HTTP API and a SignalR hub for the event stream, used by the CLI, and an MCP endpoint in
`Salon.Host`. **What exists:** a task is its own process (decided 2026-11-25); the server starts,
watches and shows tasks through their folders; salon's tools are served by the engine. The HTTP
API and hub are not built.

**Live control of a running step** (stopping it, for one) needs a channel from the server to the
task's process. It is not designed. Declining a task that runs stops it; a single step cannot be
stopped. Any stop should ask first and name what stops.

## Desktop companion, logon start, updates

- **A tray icon**, separate from the service: opens the page, says what waits on the person, tells
  them when a gate opens, offers an installed update, and restarts the service on an update. Not
  built.
- **Starting at logon** as an ordinary user process (not a Windows service, which would lack the
  person's git credentials and provider login). Not built.
- **The update flow:** install beside, check, move the pointer, restart the service, and keep the
  pointer only if the new service answers. Versions side by side and task pinning exist. Whether
  every step of this flow is built was not checked here.
- **A desktop shell** (MAUI Blazor Hybrid) is not planned; keeping the components in `Salon.UI`
  leaves it cheap later. Native MAUI XAML was judged weak for graphs and diffs and has no Linux or
  browser; Avalonia would be a second UI technology.

## Listening beyond localhost

The browser view would work from a phone or another machine on the network if the server were
told to listen beyond localhost. Off by default, and today not possible. It needs sign-in first.

## Chaining the Desk's proposals

A proposal of the Desk cannot be named in `after`, so work cannot be chained on a task that is
only proposed; it waits until the task has started and has an address. Chaining is not built.

## The page's plane

A thing starting or finishing can still move other things on the plane. **Stage 2, kept slots**,
would hold each thing's place. It is not built and not decided
(`plans/done/plane_stable_layout_plan.md`).

## Numbers to look at again

- The machine queue's claim estimate (largest of the last five runs, a quarter more, a tenth of
  memory left free) is provisional until a day of real tasks is measured.
- A `look` claims a third of the budget, since nothing measures it.
- The limits of the eval task cases are guesses until a baseline is measured.

## What using salon on salon does not show

Salon's repository is new, small, single-language .NET with one developer. It says little about
large codebases, other languages or several people sharing a project, so the second real user
should be an existing project.
