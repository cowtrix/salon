---
task: 20261129-2334-reviewed-2
address: SAL-TK-81
workflow: reviewed
stopped: gate
started: 2026-11-29T12:34:54Z
ended: 2026-11-29T12:38:53Z
branch: sal/tk-81
base: fe535f9a75d1f410191beee8cad37cb5f357372f
tokens: 87290
budget: 0
---

# Task 20261129-2334-reviewed-2

## Task

> First half of step R6 of docs/salon/plans/rights_plan.md. Read the plan's Decided section, Proposed shape items 5, 8 and 10, "Cost and fit" (Address rules) and the R6 step. The only HTTP client now in src is in src/Salon.Cli/Installer.cs; it has none of the rules needed, so do not reuse it. Salon.Core has no I/O, so the class belongs in src/Salon.Engine.
>
> Wanted: a new class in Salon.Engine (for example WebFetcher) that fetches one URL read-only (GET, no cookies, no credentials) and returns text, with these rules, all taking the offered host list and limits as arguments (from the `rights` config of R2; read SalonConfig.cs):
> - host: the URL's host must be on the list; `any` is in the type but the class refuses it unless told it is allowed.
> - a URL with a query string is refused; only http and https.
> - localhost, private, link-local, loopback and cloud-metadata addresses are refused, judged by the address actually connected to (what a name resolves to), not only by the name.
> - redirects are followed by the class itself, one hop at a time, each hop checked by all the rules, with a limit on hops.
> - a body over the size cap, a call over the time cap are stopped with a clear message.
> - the returned text is wrapped and marked as untrusted content.
> Make the HTTP transport and the name resolver injectable so tests use fakes; a real fetch is `live` tier and not needed.
>
> Done when first-tier tests with fakes show each refusal above, a redirect off the list and a redirect to a private address refused, the size and time caps, and a successful fetch with the untrusted marking. Do not wire it to the tool server, StepTools, or events; that is R6b. Write only new files under src/Salon.Engine and tests/, plus any minimal shared change you cannot avoid, named in your account.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added `WebFetcher` in `src/Salon.Engine/WebFetcher.cs`, with first-tier tests in `tests/Salon.Engine.Tests/WebFetcherTests.cs`. The build is clean, with no warnings. The 39 `WebFetcherTests` cases pass, and I ran only those, not the whole suite. I wrote only those two new files, with no shared changes. Nothing is wired to the tool server, `StepTools` or events.  **How it works** - **Call:** `WebFetcher.FetchAsync(url, WebFetchRules)` takes the host list, byte cap, time cap, redirect limit and the `Any` and `AllowAny` flags as arguments. It returns a `WebFetchResult` carrying the text or a refusal message. The default `WebFetcher()` uses the real transport and resolver. - **Injection:** `IWebTransport` and `IHostResolver` are injectable. The real `PinnedHttpTransport` connects only to the address the fetcher has already checked and sends no cookies or credentials. It uses no proxy and follows no redirects. It was not exercised, since a real fetch is `live` tier. - **Rules checked on every hop:**   - http or https only.   - No query string, and no credentials in the URL.   - Host on the list. `any` is refused unless `AllowAny` is true, and even then the address rules still apply.   - `localhost`, `*.localhost` and `*.internal` names are refused.   - Every address a name resolves to must be public, so loopback, private, link-local, `169.254.169.254` and `fd00:ec2::254` are refused, along with the other reserved ranges, multicast and IPv4-mapped IPv6. - **Redirects:** the fetcher follows them itself, one hop at a time, up to the limit, and each hop goes through all the rules above. - **Caps:** a body over the size cap is stopped without being returned, and a call over the time cap is stopped. Both give a clear message. The time cap covers the whole call, redirect hops included. - **Untrusted marking:** the text comes back inside `<untrusted-content source="…">`, with a note that it is data and not instructions. A closing tag inside the body is escaped, so the body can't end the wrapper early.  **Tests:** each refusal in the task has a case, including a redirect off the list and a redirect to a private address. There is also a successful fetch showing the marking and the checked address, and cases for the size cap (at and over), the time cap and a failing status. | 48819 | 26ce3767 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change does everything the task asks. src/Salon.Engine/WebFetcher.cs adds WebFetcher. Its transport (IWebTransport) and name resolver (IHostResolver) can be swapped for fakes. The real transport sends a GET with no cookies, no credentials, no proxy and no automatic redirects. It connects only to the address that was checked, so a name that resolves differently on a second lookup (DNS rebinding) cannot get past the address rules. - Every rule takes the host list and limits as arguments. `any` is refused unless AllowAny is set, and it does not lift the address rules. URLs with a query string, URLs that are not http or https, and URLs carrying credentials are refused. localhost, *.internal, private, loopback, link-local, CGNAT, multicast and IPv6 unique-local addresses (fc00::/7, which covers fd00:ec2::254) are refused. The check uses every address a name resolves to, and IPv4 written inside IPv6 (::ffff:) is unwrapped first. - The class follows redirects itself, one hop at a time, and runs every rule again on each hop, up to MaxRedirects. One time limit covers the whole fetch, including reading the body. The body is read only up to the size cap. Both caps stop the fetch with a clear message. - Returned text is wrapped in an <untrusted-content> element with a note that it is data, not instructions. A closing tag inside the body is escaped so the body cannot end the wrapper early. - The change adds only two new files: src/Salon.Engine/WebFetcher.cs and tests/Salon.Engine.Tests/WebFetcherTests.cs. Nothing is wired into the tool server, StepTools or events, as the task required. There is no shared change. - The tests are first tier and use fakes. They cover each refusal, a redirect off the list, a redirect to a private literal address, a redirect to a listed name that resolves to a private address, the redirect limit, the size cap at and over the limit, the time cap and a successful wrapped fetch. All 39 cases passed when I ran them. The time-cap test waits about 100 ms on a real clock, which is acceptable for the first tier. - Minor, not blocking: IsPublic does not unwrap IPv4 addresses carried inside IPv6 by NAT64 (64:ff9b::/96), 6to4 (2002::/16), or the old IPv4-compatible form ('::a.b.c.d'). The 0.0.0.0/8 and 0.0.0.0 cases are covered. | 38471 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Engine/WebFetcher.cs`
- `tests/Salon.Engine.Tests/WebFetcherTests.cs`
