---
task: 20261225-1004-reviewed
address: SAL-TK-856
workflow: reviewed
steps: SAL-PL-79c
stopped: reviewed
started: 2026-12-24T23:04:19Z
ended: 2026-12-25T00:13:35Z
branch: sal/tk-856
base: 1a1eb3ed489a20e2daf6e62e8e72c247844c99ef
tokens: 425869
by-model: claude-opus-5-6=104743, claude-sonnet-5-6=216383
budget: 0
---

# Task 20261225-1004-reviewed

## Task

> ## What is wanted
>
> A second listener, on port 5142, that a phone reaches through the person's own proxy (Tailscale Serve), with a sign-in in front of it. It exists only where reach is on as the server starts. An unpaired device gets the pairing page and nothing else. A paired device gets salon's page until it is forgotten, reach is turned off or it goes unused for 30 days; then an open page stops within 5 seconds.
>
> What a paired device may do is the next step, SAL-PL-79d. This step refuses no single move and hides no control.
>
> The files below are where I started reading. They are no limit on where to look.
>
> ## Settled
>
> - The commands and the store are built: `src/Salon.Engine/Reach.cs`. `Take` redeems a code for a device and its secret, `Recognise` finds the device of a secret and records its use, `Devices` lists the signed-in devices without recording a use, `Host` gives the configured name or null, and `Reach.Port` is 5142.
> - **The host name is the one read at start.** `salon reach on` says that it takes effect when the server next starts, but `Reach.Host()` reads the file at every call. Compare `Host` and `Origin` with the name kept from the start. Use the store afterwards only to see that reach was turned off or a device is gone.
> - The port a request came in on tells a phone from the machine's own browser. No header is trusted for that, nor for the scheme or the address.
> - Nothing in the plan was checked against Tailscale. The reach port takes the configured name or a loopback name in `Host`, so it does not matter which one the proxy sends.
>
> See "The author's choices" in `docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md`.
>
> ## Where to start in the code
>
> - `src/Salon.Host/HostApp.cs`. The private `Build` sets up Kestrel, host filtering and the order of the middleware. `RefuseOtherOrigins` is the origin rule of port 5140. `ServeAsync` checks and announces the addresses. The public `Build` has the program's registrations, with `DataFolder` and the clock. `BuildShown` serves a made-up world and never gets a reach listener.
> - `src/Salon.Host/Components/App.razor`: sets the interactive render mode for the whole page and loads `blazor.web.js`. The pairing page uses neither, and belongs in `Salon.Host`.
> - `src/Salon.UI/Routes.razor`: the router of salon's places.
> - `ServeAsync` in `src/Salon.Cli/Program.cs`: starts the server and words the error for a port in use.
>
> ## Traps I found in reading
>
> - **The not-found page shows the sidebar.** `UseStatusCodePagesWithReExecute("/not-found")` runs the page again for a refusal with an empty body, and that page lists the repositories. A refusal on the reach port must never come out as that page: put the sign-in before it, and test the body, not only the status.
> - **Host filtering is one list for both ports** (`AllowedHosts`). Port 5140 must still refuse the outside name.
> - **`RefuseOtherOrigins` expects `http://` and the request's `Host`.** On the reach port the only origin is `https://` and the configured name, also where `Host` is a loopback name.
> - **An open page is one long connection.** Its cookie is read when it opens and never again. Check the device again while the connection is open, and end the connection when the device is gone. The page must not get back in: a new connection and every other `/_blazor` request, long polling included, are checked too.
> - **The repeated check must not count as use.** `Recognise` records a use, so a check with it every few seconds would keep an open tab signed in for ever. `Devices` with `Host` tells whether the device still stands without recording anything. A request of the device's own is a use.
> - **A failed read is not a forgotten device.** `Recognise`, `Devices` and `Host` throw `ReachException` where `reach.json` cannot be opened, which can happen for a moment while another process replaces it. Refuse that one request, or read again, and do not clear the cookie. For an open page, try again within the 5 seconds and end the connection if the file still cannot be read.
> - **The first address is announced.** `ServeAsync` announces and prints `app.Urls.First()`. That must stay the main port's.
> - **The port-in-use message names the main port.** Where 5142 is the port taken, it must name 5142. `--port 5142` with reach on is the same clash.
> - **The cookie's own life.** The store decides the 30 days. A cookie that the browser drops sooner signs out a device in use.
> - **Two tests scan the source.** `HostSourceTests` in `tests/Salon.Host.Tests/HostTests.cs` forbids words such as `File.`, `Process` and `Driver` anywhere in `Salon.Host`. `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs` forbids the system clock, and `IServiceProvider` outside `HostApp.cs`.
>
> ## Not settled: choose, and say so in your account
>
> - Whether an unpaired device that asks for another page is sent to `/pair` or refused. A redirect must be relative, since the request arrives as `http`.
> - What `/pair` does on port 5140, where there is nothing to pair. `page.md` should say.
> - What a server does that starts while `reach.json` cannot be read. `server.md` says that reach then counts as off and that salon names the file. I would start port 5140 as usual, open no second listener, and print the reason.
>
> A wrong, used or expired code all give the same short answer.
>
> ## Documents
>
> - `docs/salon/manual/page.md`: `/pair` in the list at the top, and the exception to "The page is Blazor Interactive Server".
> - `docs/salon/styles/layout.md`: the pairing page, in the paragraph near the top that names the places.
> - `docs/salon/manual/server.md`: the bullet that begins "The server listens on this machine alone", as the step's line says. Under "Reach from away", take out the sentence that says the server does not yet listen on 5142: this step makes it false.
>
> ## Tests
>
> Copy `tests/Salon.Host.Tests/HostTests.cs`: its `Served` fixture starts the real server on a free port, and the tests ask it over HTTP. `Served.With(..., data: folder)` in `tests/Salon.Host.Tests/Served.cs` registers a data folder and the system clock, so a test of the 30 days needs its own clock. `HandClock` in that project does not move the date. `ServeInProcessTests` in `tests/Salon.Host.Tests/ServeTests.cs` runs a whole `salon serve`, and has the test of a port in use.
>
> Tests must be able to put the reach listener on a free port: several servers run at once, and the machine's own may hold 5142. The person's command has no option for it.
>
> Cover at least:
>
> - reach off at start: one listener;
> - reach on: both ports on the loopback address only, and the announced address is the main one;
> - an unpaired device: `/`, `/list`, a task's page, an unknown path, `/not-found` and `/_blazor` give nothing of salon's, by status and by body, while `/pair` and its files are served;
> - a right code: a cookie with `Secure`, `HttpOnly` and `SameSite=Strict`, and then the page. A wrong code: no cookie;
> - `Host` and `Origin` on the reach port, allowed and refused, and a `POST` and a WebSocket with no `Origin`;
> - **an open `/_blazor` connection of a paired device ends within 5 seconds** after `forget`, after `off` and after 30 days unused, and cannot be opened again. Test a real open connection, not only the next request;
> - a short failure to read `reach.json` does not sign a device out;
> - port 5140: 403 for each of the five headers, the outside host name still refused, and the existing tests of `HostTests` still pass.
>
> ## Done when
>
> The tests above pass with the rest of the suite, the three documents say what the server now does, and with reach off the only change is that port 5140 refuses the five headers. Say in your account what was not tried: a real proxy and a real phone are the person's trial, SAL-PL-79f.
>
> The step's line, as the user approved it: **Reach port and sign-in.** Where reach is on as the server starts, `HostApp` also listens on port 5142 of the loopback address. Where reach is off, the server has no second listener. The reach port takes the configured host name or a loopback name in `Host`, takes no `Origin` but `https://` and the configured name, and refuses a `POST` or a WebSocket with no `Origin`. A device that is not paired gets the pairing page at `/pair`, a page of its own with the field for the code and none of the page's places, and the files the pairing page needs, and nothing else: no other page of salon's and no `/_blazor` connection. The pairing page is therefore drawn without the interactive render mode. The right code gives a cookie that is `Secure`, `HttpOnly` and `SameSite=Strict`, set as `Secure` although the request arrives as `http`, using the devices of `src/Salon.Engine/Reach.cs`. After `salon reach forget`, `salon reach off` or 30 days unused, an open page of the device gets no more updates and makes no move within 5 seconds: a check of the cookie at the first request alone is not enough. Port 5140 keeps what it does now, and also answers 403 to a request that carries `X-Forwarded-For`, `X-Forwarded-Host`, `X-Forwarded-Proto`, `Forwarded` or `Tailscale-User-Login`. The step updates three documents. `docs/salon/manual/page.md` gains `/pair` in its list of paths, and says that the pairing page is the one page without the render mode that `App.razor` sets for the whole page. `docs/salon/styles/layout.md` names the pairing page beside the Usage page. In `docs/salon/manual/server.md`, the lines "The server listens on this machine alone and refuses a request from another host or origin. It takes one user for granted" are changed: both ports listen on the loopback address alone, the lines' rules hold for port 5140, and the reach port takes a paired device's request from outside, by way of the proxy. The test to copy is `tests/Salon.Host.Tests/HostTests.cs`; the server as started is what is tested. A test is to catch an unpaired device reading a page, a forgotten device's open page still deciding, and a proxy pointed at port 5140 seeing the page.
>
> This is step SAL-PL-79c of the plan in docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-79c is built and ticked. Where reach is on as the server starts, salon also listens on port 5142 of the loopback address, with a sign-in in front of it.  **What it does** - **Unpaired device:** it gets the pairing page and its stylesheet, and nothing else. Its requests never reach salon's router or status pages, so a refusal can't come out as the not-found page with the sidebar. - **Signing in:** the right code sets a `__Host-` cookie with `Secure`, `HttpOnly` and `SameSite=Strict`. It lasts 400 days and is renewed on page loads, so the store alone decides the 30 days. - **Open pages:** each is re-checked every second without counting as use, and cut off when its device no longer stands. Three failed reads of `reach.json` in a row also cut it off. - **Port 5140:** it now answers 403 to the five proxy headers and still refuses the outside host name.  **Choices the task left to me** - An unpaired `GET` of another page is redirected to `/pair`. Anything else, including `/_blazor`, gets 401, or 403 where the origin is wrong. - On port 5140, `/pair` is left as not found. - If `reach.json` can't be read at start, port 5140 is served as usual, there is no second listener, and the reason is printed. - Traffic on an open connection (`/_blazor?id=…`) doesn't count as use, long polling included. Otherwise an idle long-polling tab would stay signed in for ever. - A wrong or used code gets "That code did not work."; an expired one takes the same path.  **Files outside the plan's list** - `src/Salon.Engine/Reach.cs`: new `Find`, which looks up a device by its secret without recording a use. The long-polling rule needs it. - `src/Salon.UI/wwwroot/salon.css`: three `.pair` rules for the pairing page.  The three documents are updated, and no package or reference was added.  **Tests** - New tests are in `ReachHostTests`, plus one in `ServeTests` for a taken reach port. - The build and the selected host, reach and source-scan tests passed, process tier included. - The last wider run had one failure: `SkinSeamTests` rejected the word "zooms" in my CSS comment. I reworded it and re-ran that test class, which passed. - I didn't run the whole suite; the `check` step does that. - `look` can't serve reach, so I viewed the pairing page at phone width through a temporary route, which I removed.  **Not verified** - No real proxy or phone was tried; that is SAL-PL-79f. - No browser ran the live page through the reach port. The tests open a real `/_blazor` WebSocket and complete the handshake, but start no page session. - Because the cookie is `SameSite=Strict`, a paired phone following a link from another app may be shown the pairing page. Opening a bookmark or typing the address should not do this. | 216383 | 3ec1c223 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Live page not driven through the reach port   ReachHostTests opens a real /_blazor WebSocket and completes the SignalR handshake, but starts no circuit, so no move was made from a browser on the reach port and then cut off. The cut-off is context.Abort() on the request that carries the connection, and later requests to /_blazor are checked for the device, so by reading a circuit goes the same way. Long polling after a sign-out is tested only as a refused next request. No real proxy or phone was tried: that is SAL-PL-79f, which should also show that Tailscale Serve passes Origin on unchanged, since every POST and WebSocket depends on it. - unverified: Pairing page not seen drawn   look serves a made-up world, which has no reach listener, and /pair on the machine's own port is not found. I read PairPage.razor and the .pair rules in salon.css and did not see the page. The author saw it at phone width through a temporary route, since removed. - follow-up: No test holds the cut-off when reach.json stays unreadable   ReachSignIn.EndWhenSignedOutAsync ends an open page after three failed reads in a row, and server.md promises it. A_reach_file_that_cannot_be_read_for_a_moment_signs_no_device_out holds only the short failure. If the count were lost, a page would stay open for as long as the file could not be read, and no test would fail. A case that keeps the file locked until the connection ends, within 5 seconds, would hold it. - follow-up: A tab in daily use can reach the 30 days   Nothing sent over an open connection (/_blazor?id=…) counts as use, including a person's own clicks. A tab kept open and used, with no page load and no reconnect for 30 days, is therefore signed out. A reconnect does count, through /_blazor/negotiate, so a phone that sleeps will rarely meet this. server.md says only that loading a page is use, and could say that reconnecting is too. SAL-PL-79d, which sees each move where it is taken, could record a move as use. | 209486 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,509 tests passed

## Tool calls

- implement attempt 1: `read_file` 21, `list_files` 2, `search_files` 15, `build` 3, `test` 7, `look` 2, `plan_step` 1
- review attempt 1: `read_file` 14, `list_files` 1, `search_files` 5, `test` 1

## Friction

- waited: 53 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Live page not driven through the reach port   ReachHostTests opens a real /_blazor WebSocket and completes the SignalR handshake, but starts no circuit, so no move was made from a browser on the reach port and then cut off. The cut-off is context.Abort() on the request that carries the connection, and later requests to /_blazor are checked for the device, so by reading a circuit goes the same way. Long polling after a sign-out is tested only as a refused next request. No real proxy or phone was tried: that is SAL-PL-79f, which should also show that Tailscale Serve passes Origin on unchanged, since every POST and WebSocket depends on it. - unverified: Pairing page not seen drawn   look serves a made-up world, which has no reach listener, and /pair on the machine's own port is not found. I read PairPage.razor and the .pair rules in salon.css and did not see the page. The author saw it at phone width through a temporary route, since removed. - follow-up: No test holds the cut-off when reach.json stays unreadable   ReachSignIn.EndWhenSignedOutAsync ends an open page after three failed reads in a row, and server.md promises it. A_reach_file_that_cannot_be_read_for_a_moment_signs_no_device_out holds only the short failure. If the count were lost, a page would stay open for as long as the file could not be read, and no test would fail. A case that keeps the file locked until the connection ends, within 5 seconds, would hold it. - follow-up: A tab in daily use can reach the 30 days   Nothing sent over an open connection (/_blazor?id=…) counts as use, including a person's own clicks. A tab kept open and used, with no page load and no reconnect for 30 days, is therefore signed out. A reconnect does count, through /_blazor/negotiate, so a phone that sleeps will rarely meet this. server.md says only that loading a page is use, and could say that reconnecting is too. SAL-PL-79d, which sees each move where it is taken, could record a move as use."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Engine/Reach.cs`
- `src/Salon.Host/Components/PairPage.razor`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/ReachSignIn.cs`
- `src/Salon.Host/Registrations.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/ReachHostTests.cs`
- `tests/Salon.Host.Tests/ServeTests.cs`
