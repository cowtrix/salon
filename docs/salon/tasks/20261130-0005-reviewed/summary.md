---
task: 20261130-0005-reviewed
address: SAL-TK-84
workflow: reviewed
stopped: gate
started: 2026-11-29T13:05:22Z
ended: 2026-11-29T13:08:31Z
branch: sal/tk-84
base: 8235307b3e772330ae6be9761cb6aaaf1a115f0f
tokens: 95356
budget: 0
---

# Task 20261130-0005-reviewed

## Task

> Finish step R7 of docs/salon/plans/rights_plan.md ("The `any` setting"). Read the R7 step and Proposed shape items 2, 8 and 10 first. Read yourself: src/Salon.Engine/StepTools.cs (FetchAsync, about line 306; it passes `AllowAny: false` to WebFetchRules at about line 331), src/Salon.Engine/WebFetcher.cs (how `Any` and `AllowAny` are used), SalonConfig.cs (the web-read offer and its `Any` flag), and what Assembly.Hold and Preflight.Check already do for `any`.
>
> Wanted: FetchAsync passes the repository's offer, so `AllowAny` is true only when the `rights` config offers `any`. Check that a step granted `any` then fetches an arbitrary public host, while the address rules (no localhost, private, link-local or metadata addresses, checked on the connected address and again after each redirect, size, time and count caps) still hold. Check that the host-list filter at line 327 does not wrongly empty the rules when the grant is `any`. If Assembly.Hold or Preflight lack any part of the R7 refusal (any refused while off, accepted when on, never widened by a proposal), add it and say so.
>
> Done when tests show: `any` is refused with the reason while the repository does not offer it; accepted when it does; a proposal cannot widen a narrower offer; and with `any` a private address and a redirect to one are still refused. Write only under src/ and tests/, in the first tier. In your account, name any member that differs from the plan.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: R7 is finished: a step granted `any` now fetches an arbitrary public host when the repository offers it. The select run of `FetchToolTests`, `StepRightsTests` and `WebFetcherTests` passed, 11 in Core and 54 in Engine. I did not run the full first tier.  **The fix** - `FetchAsync` in `src/Salon.Engine/StepTools.cs` passed `AllowAny: false`, so `any` could never work. It now passes `AllowAny: offered.Any`, the repository's `rights` offer. - The host-list filter at line 327 does not empty the rules wrongly. A grant of `any` carries no hosts, so the list is empty, and `WebFetcher` skips the list check when `Any` is set.  **Already in place, so nothing added** - `Rights.Refusals` already refuses `any` while it is off, with the reason and what the repository does offer. It accepts `any` when on, and it refuses a host that is not on the offered list, so a proposal cannot widen a narrower offer. - `Assembly.Hold` (`Assembly.cs:129`) and `Preflight.Check` (`SalonConfig.cs:239`) both call it. Existing tests in `StepRightsTests` and `AssemblyTests` cover the refuse/accept pair. I added no refusal to either. - I did not touch `ProposalView.razor`, which already says in plain words that the step "Can read the whole web".  **Tests added in `FetchToolTests.cs`** (first tier) - `any` is refused with the reason while the repository does not offer it. This test existed already. - `any` fetches an arbitrary public host when the repository offers it. - A grant of a host the repository does not offer stays refused. - With `any`, these are still refused: `10.0.0.5`, `127.0.0.1`, `169.254.169.254` and `localhost`. - With `any`, a redirect to `192.168.1.10` is refused. - To support the redirect test, the fake transport can now return a 302 on its first call.  **Differences from the plan** - I found none in the members I read. The plan puts the `any` flag in `rights`, and it is `WebReadConfig.Any`. - R7's file list also names `SalonJson.cs`, `ProposalView.razor` and `Assembly.cs`. This step needed no change in them. | 47773 | d931da9f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - StepTools.FetchAsync (src/Salon.Engine/StepTools.cs:331) now passes `AllowAny: offered.Any`. So `any` is honoured only when the repository's `rights.web-read` offers it. The `any` refusal in WebFetcher.FetchAsync (WebFetcher.cs:144-146) still applies when the offer is off, and the existing test FetchToolTests.Any_is_refused_while_the_repository_does_not_allow_it covers that. - The host-list filter at StepTools.cs:327 does not break a grant of `any`. Such a grant has no hosts, so the filtered list is empty, but the rules still carry `Any: grant.Any`, and CheckHost skips the list check when any is set. A grant that names "any" as a host instead of using the flag is already refused by Rights.Refusals, because that host is not on the offered list. So the filter dropping it adds no new hole. - The address rules still hold with `any`. CheckHost refuses localhost and .internal names, and ResolveCheckedAsync checks every literal or resolved address on every hop, redirects included. The new tests show a private, loopback, metadata or localhost target is refused before any transport call, and that a redirect to 192.168.1.10 is refused with 'private' in the reason after exactly one call. A public host is fetched when the repository offers `any`. - Assembly.Hold and Preflight needed no change. Both go through Rights.Refusals, which refuses `any` with the reason while the repository does not offer it, accepts it when it does, refuses a grant of both hosts and `any`, and refuses any host off the offered list. These cases are tested in StepRightsTests: Any_is_refused_while_not_offered_and_accepted_when_it_is, A_host_off_the_offered_list_is_refused and Preflight_refuses_what_hold_refuses_for_a_stored_workflow. - Minor: the new test A_grant_of_a_host_the_repository_does_not_offer_is_not_widened_by_any_being_offered_elsewhere uses Config(), which does not offer `any`, so its name overstates what it shows. Also, Any_still_refuses_private_addresses checks only the exit code and transport calls, not the reason text. Neither weakens what the task asked for. - I ran FetchToolTests, StepRightsTests and WebFetcherTests: 65 tests, all passed. All the new tests are in the first tier, and the change touches only src/ and tests/. | 47583 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `test` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Engine.Tests/FetchToolTests.cs`
