---
task: 20261217-1046-reviewed
address: SAL-TK-507
workflow: reviewed
steps: SAL-PL-42d
stopped: reviewed
started: 2026-12-16T23:46:07Z
ended: 2026-12-17T00:02:26Z
branch: sal/tk-507
base: ec8eced03318993b9fb5fc6cb1019fbfc68ae775
tokens: 290527
by-model: claude-opus-5-5=55648, claude-sonnet-5-5=179231
budget: 0
---

# Task 20261217-1046-reviewed

## Task

> Goal: `serve --mock` shows limits, weights and the time zone on Usage, and the limit views are inspected. Read docs/salon/plans/SAL-PL-42-usage-and-friction.md, AGENTS.md and docs/salon/styles/audit.md. UI text must be plain and human, not "agent writing".
>
> Where: MockApp in src/Salon.Cli/Program.cs registers the mock world's feeds. MockWorld (src/Salon.Mock/MockWorld.cs) already implements IUsageFeed, so register it there as IUsageFeed beside the others. In src/Salon.Mock/Scenes.cs the scene `usage` already has repositories within the limit, with no limit, at the limit and with nothing spent; its comment says the limits are seen only where the page is given the world as its usage feed, so bring that comment up to date.
>
> Steps a and b, both merged, changed Usage: the current period with its zone, range selector, breakdowns, then "Passed on rerun" with a shared test name display. Neither could see limits, weights or a zone in the browser, so look at those carefully.
>
> Inspect with `look` (build first) the `usage` scene: the empty (nothing spent), unlimited and at-limit repositories, the meters, the time zone and each range, light and dark, at 1280x720 and 390x844, with pointer and keyboard. Other parts of the page may read the usage feed once it is registered, so check them too, and another scene or two. Fix what is wrong on Usage (src/Salon.UI), with a test in tests/Salon.UI.Tests for a behaviour you change. The mock app registers no ISpendingCommands, so "Allow more" is not shown; adding it is not part of this step.
>
> Update docs/salon/manual/page.md if behaviour or the scene's description changes, and section 3 of docs/salon/design.md for a design decision. Run the relevant first-tier tests. In your account give the scene, steps, result and any view not looked at.
>
> The step's line, as the user approved it: **Limits shown in the mock app.** In src/Salon.Cli/Program.cs register the mock world as the usage feed, so `serve --mock` shows limits, weights and the time zone on Usage. Inspect the empty, unlimited and at-limit repositories in light and dark at 1280 × 720 and 390 × 844, and fix what that shows wrong on Usage.
>
> This is step SAL-PL-42d of the plan in docs/salon/plans/SAL-PL-42-usage-and-friction.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `serve --mock` now shows limits, weights and the time zone on Usage, and SAL-PL-42d is ticked.  **Changes** - `src/Salon.Cli/Program.cs`: registers the mock world as `IUsageFeed`. - `src/Salon.UI/wwwroot/salon.css`: the limit meters sat at the top of their rows and are now level with them. On phones, the "Model" label was bold like its value and no longer is. - `src/Salon.Mock/MockTask.cs`: mock tasks had no provider, so one model showed twice, once as "Unnamed". They now use `fake`, as the mock Desks do. - The scene comment and `docs/salon/manual/page.md` are updated. I made no design decision, so `design.md` is unchanged.  **What I inspected**  \| Scene \| What I did \| Result \| \|---\|---\|---\| \| `usage` at 1280×720 \| Looked in light and dark, clicked the ranges, and used Tab, Enter and Space on them \| Within-limit, no-limit, at-limit and nothing-spent repositories read correctly, and so does the time zone. Keyboard focus is visible. \| \| `usage` at 390×844 \| Looked in light and dark, clicked the ranges and used Shift+Tab \| Rows stack cleanly after the label fix. \| \| `quiet-task`, `plan-tree`, `plan-pair` \| Opened Usage \| UTC shows no time zone label, and "None" shows where there is no limit. \| \| `usage` on `/list` and `/plane` \| Looked at 1280×720 in light \| Nothing looked wrong. Only Usage reads the new feed in the mock app. \|  The dark views were checked before the last fixes at 1280×720 and after them at 390×844.  The build passes, and so do the selected tests, including the server tests in the slower tier. I added no test: the fixes are styling and mock data, and a test of the registration would have to go outside the folders this plan may change.  **Not seen** - The messages "No tokens reported yet" and "Nothing spent in this range". - The hint on "Passed on rerun", which didn't show in a capture. This step didn't change it. - The provider-limit banner in mock scenes, which will now name `fake`. - "Allow more", which the mock app doesn't offer. | 147747 | cccab0e0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Manual puts `usage` under "with the bar's panel opened"   docs/salon/manual/page.md line 293: the new clause about `usage` went into the sentence that starts "With the bar's panel opened, `questions` shows … `gate-asks` … `escalation-chat` …". That sentence now says Usage's limits are seen with the bar's panel opened, which is wrong. Usage is its own page (/usage), and the bar plays no part. Give `usage` its own sentence, for example "`usage` shows Usage with limits, weights and a time zone for four repositories: one within its limit, one with none, one at it and one that has spent nothing." Or put it in brackets after `usage` in the list of scenes, as `long-names` and `inspector` are. - note: Usage seen in mock: limits, weights, zone read right   I built the project and looked at the `usage` scene on /usage. At 1280×720 in dark, top and scrolled: This period shows "Time zone: Australia/Sydney", demo at 11,965 of 2,000,000 with a near-empty meter, atlas with limit "None" and no meter, ledger at 200,000 of 200,000 with a full red meter, and orchard at 0 of 500,000. The meters sit level with their rows. By model shows weights 1, 0.2 and 0.5, all with provider "fake". By repository, By day and Passed on rerun look right. At 390×844 in light, the stacked rows are clean, and "Period", "Weighted tokens" and "Limit" are muted and not bold. The registration in Program.cs is one line beside the other feeds, and the scene comment is up to date. - note: Mock tasks now name provider `fake` in every scene   src/Salon.Mock/MockTask.cs sets Provider = "fake" for all mock tasks. This removes the duplicate "Unnamed" model row and matches the mock Desks. It changes every scene, for example the provider-limit banner text. That is fine for mock data. No test was added: the changes are styling and mock data, and AGENTS.md rules out tests that restate those. - unverified: Ranges and keyboard not walked again by the reviewer   My click on "Today" after scrolling failed because the tab was out of view, so I did not switch ranges or use the keyboard myself. I relied on the author's account for those, and for the other scenes (quiet-task, plan-tree, plan-pair). | 61476 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `serve --mock` now shows limits, weights and the time zone on Usage, and SAL-PL-42d is ticked.  **Changes** - `src/Salon.Cli/Program.cs`: registers the mock world as `IUsageFeed`. - `src/Salon.UI/wwwroot/salon.css`: the limit meters sat at the top of their rows and are now level with them. On phones, the "Model" label was bold like its value and no longer is. - `src/Salon.Mock/MockTask.cs`: mock tasks had no provider, so one model showed twice, once as "Unnamed". They now use `fake`, as the mock Desks do. - The comment on the `usage` scene is up to date. - `docs/salon/manual/page.md` says the feed is needed for limits and the zone. The review found that the description of `usage` sat in the sentence about opening the bar's panel. It is now in brackets after `usage` in the list of scenes. - I made no design decision, so `design.md` is unchanged.  **What I inspected (first attempt)**  \| Scene \| What I did \| Result \| \|---\|---\|---\| \| `usage` at 1280×720 \| Looked in light and dark, clicked the ranges, and used Tab, Enter and Space on them \| Within-limit, no-limit, at-limit and nothing-spent repositories read correctly, and so does the time zone. Keyboard focus is visible. \| \| `usage` at 390×844 \| Looked in light and dark, clicked the ranges and used Shift+Tab \| Rows stack cleanly after the label fix. \| \| `quiet-task`, `plan-tree`, `plan-pair` \| Opened Usage \| UTC shows no time zone label, and "None" shows where there is no limit. \| \| `usage` on `/list` and `/plane` \| Looked at 1280×720 in light \| Nothing looked wrong. Only Usage reads the new feed in the mock app. \|  I checked the dark views at 1280×720 before the last style fixes, and at 390×844 after them. The reviewer then checked 1280×720 in dark and 390×844 in light on the fixed version.  **Tests** The build passes after this attempt's manual edit. I did not rerun tests for that edit. In the first attempt the selected tests passed, including the server tests in the slower tier. I added no test: the fixes are styling and mock data, and a test of the registration would have to go outside the folders this plan may change.  **Not seen** - The messages "No tokens reported yet" and "Nothing spent in this range". - The hint on "Passed on rerun", which didn't show in a capture. This step didn't change it. - The provider-limit banner in mock scenes, which will now name `fake`. - "Allow more", which the mock app doesn't offer. | 31484 | 7cd4435e |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Manual's scene line for `usage` is mended   docs/salon/manual/page.md line 293: the description of `usage` now sits in brackets after the scene's name in the list, as `long-names` and `inspector` do. It no longer appears in the "With the bar's panel opened" sentence. That sentence is back to how it read before. The text is right: limits, weights, a time zone, and repositories within their limit, with none, at it and with nothing spent. - note: Ranges by pointer and keyboard checked in `usage`   I built the project and looked at `usage` on /usage at 1280×720 in light. This period shows Time zone: Australia/Sydney. demo is at 11,965 of 2,000,000, atlas has limit None and no meter, ledger is at 200,000 of 200,000 with a full red meter, and orchard is at 0 of 500,000. The meters sit level with their rows. By model shows the provider fake with weights 1, 0.2 and 0.5. Clicking Today kept Today selected. Tab then Enter moved to 7 days: its focus ring shows, By model's figures change (total 216,695 against 214,330), and This period stays the same. This closes the earlier unverified finding on ranges and the keyboard. - note: Rest of the change unchanged since the last review   Since the last review, only page.md changed. The rest is as it was then: the IUsageFeed registration in Program.cs, Provider = "fake" on mock tasks, the updated scene comment, two CSS rules (meters level with their rows, the label's weight on phones) and the tick on SAL-PL-42d. The step is built whole. No test was added, which fits AGENTS.md: the changes are styling and mock data. The build passes, and the check run passed 8,198 tests. - unverified: Dark mode, 390×844 and other scenes not looked at again   In this review I looked only at light mode at 1280×720 in `usage`. The previous review looked at dark at 1280×720 and light at 390×844. For dark at 390×844 and the other scenes, I rely on the author's account. | 49820 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,198 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,198 tests passed

## Tool calls

- implement attempt 1: `read_file` 35, `search_files` 27, `build` 3, `look` 12, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 5, `build` 1, `look` 2, `search_files` 1
- implement attempt 2: `search_files` 3, `read_file` 2, `build` 1
- review attempt 2: `read_file` 5, `build` 1, `look` 1

## Loops

- review back to implement, iteration 1

## Friction

- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 31484 weighted tokens
- review finding: review attempt 2: passed with findings: "- note: Manual's scene line for `usage` is mended   docs/salon/manual/page.md line 293: the description of `usage` now sits in brackets after the scene's name in the list, as `long-names` and `inspector` do. It no longer appears in the "With the bar's panel opened" sentence. That sentence is back to how it read before. The text is right: limits, weights, a time zone, and repositories within their limit, with none, at it and with nothing spent. - note: Ranges by pointer and keyboard checked in `usage`   I built the project and looked at `usage` on /usage at 1280×720 in light. This period shows Time zone: Australia/Sydney. demo is at 11,965 of 2,000,000, atlas has limit None and no meter, ledger is at 200,000 of 200,000 with a full red meter, and orchard is at 0 of 500,000. The meters sit level with their rows. By model shows the provider fake with weights 1, 0.2 and 0.5. Clicking Today kept Today selected. Tab then Enter moved to 7 days: its focus ring shows, By model's figures change (total 216,695 against 214,330), and This period stays the same. This closes the earlier unverified finding on ranges and the keyboard. - note: Rest of the change unchanged since the last review   Since the last review, only page.md changed. The rest is as it was then: the IUsageFeed registration in Program.cs, Provider = "fake" on mock tasks, the updated scene comment, two CSS rules (meters level with their rows, the label's weight on phones) and the tick on SAL-PL-42d. The step is built whole. No test was added, which fits AGENTS.md: the changes are styling and mock data. The build passes, and the check run passed 8,198 tests. - unverified: Dark mode, 390×844 and other scenes not looked at again   In this review I looked only at light mode at 1280×720 in `usage`. The previous review looked at dark at 1280×720 and light at 390×844. For dark at 390×844 and the other scenes, I rely on the author's account."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/wwwroot/salon.css`
