---
task: 20261217-1001-reviewed
address: SAL-TK-504
workflow: reviewed
steps: SAL-PL-42a
stopped: reviewed
started: 2026-12-16T23:01:38Z
ended: 2026-12-16T23:16:24Z
branch: sal/tk-504
base: 76ea2e6871328035720a6462dbb49869d2cebe34
tokens: 316050
by-model: claude-opus-5-5=41846, claude-sonnet-5-5=232358
budget: 0
---

# Task 20261217-1001-reviewed

## Task

> Goal: make spending and limits on /usage easy to compare. Read docs/salon/plans/SAL-PL-42-usage-and-friction.md, AGENTS.md and docs/salon/styles/audit.md. UI text must be plain and human, not "agent writing".
>
> Where: src/Salon.UI/Pages/UsagePage.razor, src/Salon.UI/wwwroot/salon.css, tests in tests/Salon.UI.Tests/UsagePageTests.cs (FakeUsageFeed is there; UnchangedPassPageTests.cs covers the rerun panel).
>
> Wanted:
> - The "This period" panel shows each repository's current limit period with the actual time zone it is counted in (IUsageFeed.Zone, UTC without a feed). A zone's id or standard name can mislead under daylight saving, so make the offset in force unambiguous. The period does not follow the range selector.
> - Today, 7 days and All sit beside the figures they filter. Order: this period, range selector, by model, by repository, by day, then "Passed on rerun". The rerun list covers all time: it must not look filtered by the selector, including when the range has no spending.
> - Token totals are labelled "Weighted tokens". Do not relabel raw In, Out or daily Tokens figures as weighted.
> - Keep the limit actions (AllowMore), their errors, the meter, "None" for no limit, the blank cells for a repository not yet read, "Cannot be read." for reruns, and the case with rerun data but no spending.
> - Leave the display of test identifiers to step b.
>
> Tests: add one for a local day boundary in a zone other than UTC (A_day_is_a_local_day_in_the_feeds_zone already exists; extend it to the period and its zone label where useful) and one showing that switching ranges leaves the current limit period and its figures unchanged. Run the relevant first-tier tests.
>
> Mock: add the states needed to inspect empty, unlimited and at-limit repositories to src/Salon.Mock (scenes in Scenes.cs). MockWorld does not implement IUsageFeed, and the mock app registers its services in MockApp in src/Salon.Cli/Program.cs, which is outside your territory: do not change it. So `serve --mock` shows no limits, weights or zone. Implementing IUsageFeed on MockWorld is inside the territory and is wanted, so that one registration line is all that remains. Cover the limit states with bUnit tests, and say in your account which of them you could not look at.
>
> Docs: update docs/salon/manual/page.md for the changed behaviour (and its list of scenes if you add one), and record design decisions in section 3 of docs/salon/design.md.
>
> Inspect with `look` (build first), light and dark, at 1280x720 and 390x844, and walk the range selector and limit controls you can reach with pointer and keyboard. In your account give the scene, steps, result and any view not looked at.
>
> The step's line, as the user approved it: **Usage periods and spending first.** In Pages/UsagePage.razor and wwwroot/salon.css show the current limit period with its actual time zone. Keep Today, 7 days and All beside the figures they filter. Show model, repository and daily breakdowns before reruns. Use Weighted tokens for token totals. Preserve limit actions, errors and the case with only rerun data. Test a local day boundary outside UTC and switching ranges without changing the current limit period. Inspect empty, unlimited and at-limit repositories.
>
> This is step SAL-PL-42a of the plan in docs/salon/plans/SAL-PL-42-usage-and-friction.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-42a` is built and ticked. The last build passed, and the selected tests passed (332 of 332, first-tier filter). I didn't run the whole suite, so that's left to the check step.  **What changed** - **Order:** `/usage` now shows This period, then Today / 7 days / All, then by model, by repository and by day. "Passed on rerun" comes last, marked "All time". - **Period and zone:** each period shows the offset in force, such as "08:00–16:00 UTC+01:00". Where the zone isn't UTC, the heading also names it. On Windows that name is the Windows id, such as "GMT Standard Time", which is why the offset matters. - **Labels:** token totals read "Weighted tokens". In, Out and daily Tokens are unchanged. - **Narrow screens:** the This period and By model tables stack their rows, because By model overflowed at 390px. - **Tests:** I extended the local-day test and added tests for daylight saving, for switching ranges, and for a repository that has spent nothing. Existing tests cover unlimited and at-limit. - **Mock:** `MockWorld` now implements `IUsageFeed`, and a new `usage` scene has within-limit, unlimited, at-limit and empty repositories. - **Docs:** I updated `docs/salon/manual/page.md` and section 3 of `docs/salon/design.md`.  **What I looked at** (scene `usage`, path `/usage`)  \| View \| Steps \| Result \| \|---\|---\|---\| \| 1280×720 light \| Open, click All, scroll, Shift+Tab, Enter \| Figures changed with the range and This period stayed the same. Keyboard selected 7 days with a visible focus ring. Reruns were last. \| \| 1280×720 dark \| Open, click 7 days, scroll \| Order and figures were as expected. \| \| 390×844 light \| Open; before the stacking fix, also clicked All and Today \| By model overflowed before the fix. After it, This period stacks cleanly, but I only got one picture, of the top of the page. \| \| 390×844 dark \| Scroll, click 7 days, Tab, Enter \| All was selected by keyboard, and the stacked tables fit. \|  At 390px, long test names in the rerun list still wrap badly. That display belongs to step b of `SAL-PL-42`.  **Not looked at** The mock app doesn't register the usage feed yet, so in the browser every repository shows "None" and times are UTC. I couldn't see: - the within-limit and at-limit states, or the meter - the Allow more controls, by pointer or keyboard - the time zone heading - the stacked 390px layout of a row with a meter and Allow more  The tests cover the states but not the layout.  **Left to do, outside this task's files** Registering `IUsageFeed` for `MockWorld` in `MockApp` (`src/Salon.Cli/Program.cs`) would show the limits and zone. Working Allow more buttons on the mock would also need `MockWorld` to implement `ISpendingCommands`. | 232358 | c1b47935 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Order, zone, labels and range independence hold   In UsagePage.razor the order is This period, the range tabs, By model, By repository, By day, then Passed on rerun. Passed on rerun is marked "All time" and is drawn after "Nothing spent in this range." and in the empty case too. Times() prints the offset at each end of a period and prints both where they differ. Weighted totals read "Weighted tokens". In, Out and the daily Tokens are unchanged. The limit cell, the meter, AllowMore, the blank cells for a repository not yet read and "Cannot be read." are all unchanged. The new tests for daylight saving and range switching would fail without the change. The extended local-day test checks the period across a local-day boundary and the zone label. UsagePageTests and UnchangedPassPageTests pass (90), and the build passes. - follow-up: Register MockWorld as IUsageFeed in MockApp   MockWorld now implements IUsageFeed, but MockApp in src/Salon.Cli/Program.cs lies outside this plan's territory and does not register it. Until it does, the `usage` scene shows "None" and UTC for every repository. Making the mock's Allow more buttons work would also need MockWorld to implement ISpendingCommands. - unverified: Limit states not seen in a browser   I looked at the `usage` scene at 390×844. It stacks cleanly but shows no limits, which matches the author's account. Nobody has looked at the within-limit, at-limit and empty states, the meter, the Allow more controls or the zone heading on the page. Only bUnit tests cover them. - note: Mock zone is a fixed +11 under a Sydney id   Scenes.Usage creates a zone called "Australia/Sydney" with a fixed +11:00 offset and no daylight saving. That is right for the scene's date in November, but the zone is not really Sydney. | 83692 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,132 tests passed

## Tool calls

- implement attempt 1: `read_file` 37, `search_files` 38, `list_files` 1, `build` 4, `test` 3, `look` 7, `plan_step` 1
- review attempt 1: `read_file` 5, `search_files` 2, `test` 1, `build` 1, `look` 1

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: Order, zone, labels and range independence hold   In UsagePage.razor the order is This period, the range tabs, By model, By repository, By day, then Passed on rerun. Passed on rerun is marked "All time" and is drawn after "Nothing spent in this range." and in the empty case too. Times() prints the offset at each end of a period and prints both where they differ. Weighted totals read "Weighted tokens". In, Out and the daily Tokens are unchanged. The limit cell, the meter, AllowMore, the blank cells for a repository not yet read and "Cannot be read." are all unchanged. The new tests for daylight saving and range switching would fail without the change. The extended local-day test checks the period across a local-day boundary and the zone label. UsagePageTests and UnchangedPassPageTests pass (90), and the build passes. - follow-up: Register MockWorld as IUsageFeed in MockApp   MockWorld now implements IUsageFeed, but MockApp in src/Salon.Cli/Program.cs lies outside this plan's territory and does not register it. Until it does, the `usage` scene shows "None" and UTC for every repository. Making the mock's Allow more buttons work would also need MockWorld to implement ISpendingCommands. - unverified: Limit states not seen in a browser   I looked at the `usage` scene at 390×844. It stacks cleanly but shows no limits, which matches the author's account. Nobody has looked at the within-limit, at-limit and empty states, the meter, the Allow more controls or the zone heading on the page. Only bUnit tests cover them. - note: Mock zone is a fixed +11 under a Sydney id   Scenes.Usage creates a zone called "Australia/Sydney" with a fixed +11:00 offset and no daylight saving. That is right for the scene's date in November, but the zone is not really Sydney."

Said by agents, in their own words:

- implement attempt 1:
  > InvariantGlobalization in Directory.Build.props means TimeZoneInfo cannot find IANA ids on Windows, nor convert Windows ids. A mock scene and a test using "Australia/Sydney" failed only at run time: 13 tests and one look, one extra build/test/fix cycle. A line in AGENTS.md saying so would have spared it.

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Pages/UsagePage.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/UsagePageTests.cs`
