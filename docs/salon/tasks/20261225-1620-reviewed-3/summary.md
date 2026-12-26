---
task: 20261225-1620-reviewed-3
address: SAL-TK-883
workflow: reviewed
steps: SAL-PL-79k
stopped: reviewed
started: 2026-12-25T05:20:29Z
ended: 2026-12-25T05:46:46Z
branch: sal/tk-883
base: 42c23536c5ac73b7802fdddc7158c9d89bd129f8
tokens: 259869
by-model: claude-opus-5-6=68956, claude-sonnet-5-6=121957
budget: 0
---

# Task 20261225-1620-reviewed-3

## Task

> Where to start
> - `src/Salon.Engine/Reach.cs` keeps the paired devices in `reach.json`. `Change` reads, changes and writes under a lock and drops devices past their 30 days. `Forget` removes a device's record. `Off` keeps the devices but shuts them out. `Of` is the test of a device that may be recognised: reach on and signed in. `Parse` refuses a file that lacks what a device must have. `Device` is the private record in the file, `ReachDevice` what others see.
> - `src/Salon.Engine/WebPush.cs` is new. SAL-PL-79m will call it from the server for each device that allowed notices, and will add the page's control and the wording of notices. Build neither here.
>
> Settled
> - The subscription is stored with its device in `reach.json`, so that forgetting or signing out the device removes it by the same change. A device has at most one, and a new one replaces the old. A `reach.json` written before this step, with no subscription, still reads, and its devices stay paired.
> - The devices to send to are read from the file at each send, not kept in memory. While reach is off nothing is sent; the subscription is still there when reach is on again.
> - A subscription is an endpoint, the browser's public key (`p256dh`) and its authentication secret (`auth`). It is checked when it is stored: an absolute `https` address, a key that is a valid point of P-256, and a secret of 16 bytes. A bad one is refused with a message and changes nothing.
> - A push service says that a subscription is gone with 404 or 410. Drop it then only if the device still has that same subscription, because the phone may have subscribed anew meanwhile. Any other failure drops nothing and is reported to the caller.
> - No redirect is followed: it could lead to an address that is not `https` or was never subscribed.
> - The signing keys are made once, in a file of their own in the data folder, and two processes starting at once must end with one pair. A new pair silently ends every subscription, so a key file that cannot be read is an error that names the file, never a reason to make new keys. `Hold`, `Read` and `Write` of `Reach.cs` show how a file is locked and replaced here.
> - The signed token names the push service's origin as its audience and expires within 24 hours, as RFC 8292 says. RFC 8292 lets the token carry a contact. If one is sent, it must hold nothing personal: not the person's name or address, nor a name taken from git. Check what the services' own documents ask of it and say in the account what you chose and why.
> - Neither the text nor a key or secret is written to a log or an error message.
>
> Traps
> - A phone shows nothing for a message it cannot decrypt, and the push service still answers with success. So a correct status proves nothing about the encryption: only the worked example does. Compare byte for byte with RFC 8291's example (section 5 and appendix A), with its keys and salt given from outside. In real use the salt and the sender's key pair are new for each message.
> - Look the RFCs up and do not write the example from memory. If they cannot be reached, say so in the account.
> - RFC 8291 allows one record, and push services limit the size (4096 bytes for the body is what every service must take). Refuse a text that is too long with a message, before it is sent.
> - The request needs a `TTL` header as well as the encryption and authorization headers.
> - `ES256` in the token is the two numbers side by side, not the DER form.
>
> Document
> - The summary of `Reach` says that the file holds hashes, never a code or a secret, and `docs/salon/manual/server.md` under "Reach from away" says that `reach.json` holds no secret of a device. Both stop being the whole truth once `auth` is kept there. Correct those two sentences and no more of `server.md`: SAL-PL-79h changes other parts of that file at the same time.
>
> Tests, in a new `tests/Salon.Engine.Tests/WebPushTests.cs`
> - Copy the fixture of `tests/Salon.Engine.Tests/ReachTests.cs`: a data folder of its own, the `Clock` it moves, and `Store`, which opens the file anew at each use. The tests there must go on passing.
> - Answer the requests inside the test, through a handler given to the `HttpClient` or a listener on the loopback address. The existing tests have no such handler to copy. The rule that an endpoint is `https` is not loosened for the tests.
> - Cover: the RFC's example, byte for byte; a message to a made-up subscription decrypted again with its private key; the token's signature, audience and expiry; keys the same after a second start and in two starts at once; an endpoint that is `http` refused; a forgotten device, a device unused for 30 days and any device while reach is off each sent nothing; a gone subscription dropped and a newer one kept; another failure dropping nothing; an old `reach.json` still read.
>
> Done when those tests and the rest of `Salon.Engine.Tests` pass. Whether Apple's and Google's services accept a message is not tested here; say so in the account. The trial SAL-PL-79p finds it out.
>
> The step's line, as the user approved it: **Web push sender.** `src/Salon.Engine/WebPush.cs` sends a text to a browser's push subscription, encrypted as RFC 8291 says and signed as RFC 8292 says, with keys made once and kept in the data folder, and with no new package. A subscription must be an `https` address. A subscription belongs to a paired device in `src/Salon.Engine/Reach.cs`: a device forgotten or signed out has none, and one the push service reports gone is dropped. A test is to catch a message a phone would silently throw away, against the worked example of RFC 8291, and a forgotten phone that is still sent to. No test reaches a real push service.
>
> This is step SAL-PL-79k of the plan in docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built the web push sender for `SAL-PL-79k` in `src/Salon.Engine/WebPush.cs` and ticked the step. The build passes, and all 3192 first-tier `Salon.Engine.Tests` pass, including the new `WebPushTests` and the existing `ReachTests`. I did not run the process tier, as nothing here starts git, salon or a server.  **What it does** - **Sending:** `SendAsync(text)` encrypts and signs the text for each signed-in device that has a subscription, and sends nothing while reach is off. It returns the sends that failed, each with the device id and a reason. - **Gone subscriptions:** a 404 or 410 drops the subscription, unless the device has subscribed anew in the meantime. No other failure drops anything. - **Length:** a text over 3993 bytes is refused before anything is sent. - **Keys:** they are made at first use and kept in `push-key.pem` in the data folder. The private key is not encrypted. A key file that can't be read or understood is an error naming it, and is never replaced. - **Subscriptions:** `Reach.Subscribe` checks and stores one per device, in `reach.json`.  **For `SAL-PL-79m`** - Build the sender as `new WebPush(dataFolder, reach, time, WebPush.Handler())`; that handler is what stops redirects being followed. - The page subscribes with `PublicKey()`, then the server calls `reach.Subscribe(deviceId, subscription)`. - `SendAsync` sends to every subscribed device; it cannot target just one.  **Choices** - **Contact in the token:** `mailto:salon@example.com`. It holds nothing personal and reaches nobody, as `example.com` is reserved. I recall that Apple refuses a token with no contact, or a `localhost` one, but I could not check that. - **Lifetimes:** the signed token expires after 12 hours, and a push service holds an undelivered message for one day. - **One addition:** when a phone pairs again and gives the same endpoint, the old device loses that subscription. Otherwise the phone would get each notice twice, and would still get them after the new device was forgotten.  **Files outside the step's list:** I changed `docs/salon/manual/server.md` because the task asked me to correct its sentence about `reach.json` holding no secret. I also corrected the matching summary in `Reach.cs`. No package or project reference was added.  **Not verified** - **The RFCs:** I had no web access, so the RFC 8291 worked example is written from memory. The code reproduces the whole message byte for byte from the recalled keys and salt, which a misremembered value would be very unlikely to allow. - **Real services:** nothing shows that Apple's or Google's service accepts these messages; the trial `SAL-PL-79p` will find out.  **Left undone:** the manual does not mention `push-key.pem`, or that deleting it means every phone must allow notices again. `SAL-PL-79m` could add that when it writes about notices. | 121957 | c7dd0376 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: ReadKey opens push-key.pem without sharing delete   `WebPush.ReadKey` reads with `File.ReadAllText`, which shares the file for reading only. `Reach.Read`, which the task named as the pattern, and the other shared files of `src/Salon.Engine` open with `FileShare.ReadWrite \| FileShare.Delete`, because another process may be moving the file into place at that moment. By Windows' sharing rules, a start that reads `push-key.pem` in the instant between the winner's rename and the closing of its handle gets a sharing violation. That becomes `The push keys at … could not be read`. No second pair is made and the next call works, so the settled rule of one pair holds. The cost is one failed call at first use, or a rare failure of `Starts_at_once_end_with_one_pair`. I read this from the code and did not reproduce it: that test passed in all 12 runs I made. The mend is to open the file as `Reach.Read` does. SAL-PL-79m is the first caller and could take it. - follow-up: No test holds that redirects are not followed   The rule rests on `AllowAutoRedirect = false` in `WebPush.Handler()`, and no test uses that handler. The `MovedPermanently` row of `Another_failure_drops_nothing_…` answers through the test's own `PushService` handler, which never follows a redirect, so it would pass if `Handler()` followed them. The constructor also takes any handler, so SAL-PL-79m must pass `WebPush.Handler()`. A first-tier test could send through `WebPush.Handler()` to a loopback listener that answers 301 and see that the second address is never asked. That needs only an `HttpClient`, so the https rule for endpoints stays as it is. - follow-up: The manual does not name push-key.pem   The data folder now has a private signing key in `push-key.pem`, and deleting it silently ends every subscription. `docs/salon/manual/server.md` says neither. The task limited this step to one sentence of that file, so the author rightly left it out and said so. It belongs with what SAL-PL-79m writes there about notices. - unverified: RFC 8291's example was not compared with the RFC   The author wrote the example's keys, salt and body from memory, having no web access, and said so. I had no web access either. The values agree with the ones I recall, and `Encrypt` turns the inputs into the 144-byte body exactly, authentication tag included. A wrongly recalled value would break that match, so I take the encryption as right, but nobody has compared the text with section 5 or appendix A. - unverified: Whether Apple takes salon@example.com as contact   The token's `sub` is `mailto:salon@example.com`. It holds nothing personal, as the task asks. The task also asked to check the push services' own documents on the contact. The author could not reach them and said so, and neither could I. If Apple's service refuses the address, every send to an iPhone fails with a 403, which `SendAsync` reports as a failure and which drops nothing. SAL-PL-79p should look for that status first. | 137912 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ED2BFECACF86C526`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,878 tests passed

## Tool calls

- implement attempt 1: `read_file` 6, `search_files` 8, `list_files` 1, `test` 3, `build` 2, `plan_step` 1
- review attempt 1: `read_file` 2, `test` 12, `search_files` 3

## Friction

- waited: 10 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: ReadKey opens push-key.pem without sharing delete   `WebPush.ReadKey` reads with `File.ReadAllText`, which shares the file for reading only. `Reach.Read`, which the task named as the pattern, and the other shared files of `src/Salon.Engine` open with `FileShare.ReadWrite | FileShare.Delete`, because another process may be moving the file into place at that moment. By Windows' sharing rules, a start that reads `push-key.pem` in the instant between the winner's rename and the closing of its handle gets a sharing violation. That becomes `The push keys at … could not be read`. No second pair is made and the next call works, so the settled rule of one pair holds. The cost is one failed call at first use, or a rare failure of `Starts_at_once_end_with_one_pair`. I read this from the code and did not reproduce it: that test passed in all 12 runs I made. The mend is to open the file as `Reach.Read` does. SAL-PL-79m is the first caller and could take it. - follow-up: No test holds that redirects are not followed   The rule rests on `AllowAutoRedirect = false` in `WebPush.Handler()`, and no test uses that handler. The `MovedPermanently` row of `Another_failure_drops_nothing_…` answers through the test's own `PushService` handler, which never follows a redirect, so it would pass if `Handler()` followed them. The constructor also takes any handler, so SAL-PL-79m must pass `WebPush.Handler()`. A first-tier test could send through `WebPush.Handler()` to a loopback listener that answers 301 and see that the second address is never asked. That needs only an `HttpClient`, so the https rule for endpoints stays as it is. - follow-up: The manual does not name push-key.pem   The data folder now has a private signing key in `push-key.pem`, and deleting it silently ends every subscription. `docs/salon/manual/server.md` says neither. The task limited this step to one sentence of that file, so the author rightly left it out and said so. It belongs with what SAL-PL-79m writes there about notices. - unverified: RFC 8291's example was not compared with the RFC   The author wrote the example's keys, salt and body from memory, having no web access, and said so. I had no web access either. The values agree with the ones I recall, and `Encrypt` turns the inputs into the 144-byte body exactly, authentication tag included. A wrongly recalled value would break that match, so I take the encryption as right, but nobody has compared the text with section 5 or appendix A. - unverified: Whether Apple takes salon@example.com as contact   The token's `sub` is `mailto:salon@example.com`. It holds nothing personal, as the task asks. The task also asked to check the push services' own documents on the contact. The author could not reach them and said so, and neither could I. If Apple's service refuses the address, every send to an iPhone fails with a 403, which `SendAsync` reports as a failure and which drops nothing. SAL-PL-79p should look for that status first."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/Reach.cs`
- `src/Salon.Engine/WebPush.cs`
- `tests/Salon.Engine.Tests/WebPushTests.cs`
