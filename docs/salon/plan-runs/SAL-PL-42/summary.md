---
plan: SAL-PL-42
outcome: finished
approved: 2026-12-16T04:03:42Z
ended: 2026-12-17T00:12:34Z
branch: sal/pl-42
into: main
base: a0160976a6e46bbab920f707d06ec1d70e23dd00
tokens: 1016800
budget: 1136859
---

# Plan SAL-PL-42

Finished: its last gate, c, landed in main.

## Steps

- **a** **Usage periods and spending first.** In Pages/UsagePage.razor and wwwroot/salon.css show the current limit period with its actual time zone. Keep Today, 7 days and All beside the figures they filter. Show model, repository and daily breakdowns before reruns. Use Weighted tokens for token totals. Preserve limit actions, errors and the case with only rerun data. Test a local day boundary outside UTC and switching ranges without changing the current limit period. Inspect empty, unlimited and at-limit repositories.
  Size: unmarked. SAL-TK-504 (316,050 weighted tokens): merged.
- **b** **Readable reruns on both pages.** In Pages/FrictionPage.razor, Pages/UsagePage.razor, Components/ and wwwroot/salon.css share a test identifier display. Lead with the method in readable words, then the class. Preserve parameters and offer the exact identifier for selection and copying. Keep unfamiliar formats intact. Use Passed on rerun, Last seen for the timestamp and a count label that names what was counted. Retain the reason in a hint. Test identical methods in different classes and parameterised cases without merging rows or altering counts. Walk a long name on both pages.
  Size: unmarked. SAL-TK-505 (296,318 weighted tokens): merged.
- **d** **Limits shown in the mock app.** In src/Salon.Cli/Program.cs register the mock world as the usage feed, so `serve --mock` shows limits, weights and the time zone on Usage. Inspect the empty, unlimited and at-limit repositories in light and dark at 1280 × 720 and 390 × 844, and fix what that shows wrong on Usage.
  Size: unmarked. SAL-TK-507 (290,527 weighted tokens): merged.
- **c** **Usage and rerun reports.** Review period boundaries, totals, the two sources of reruns and access to exact test names.
  Landed 2026-12-17T00:12:34Z.

## Landings

- 2026-12-17T00:12:30Z gate c: approved by cowtrix.
- 2026-12-17T00:12:34Z gate c: landed.

## Changes

- 2026-12-16T23:01:48Z change 1 proposed: Seeing limits in the mock page needs one line in src/Salon.Cli/Program.cs; without it, unlimited and at-limit views go unlooked at.
  - Territory: src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.UI.Tests/**, tests/Salon.Engine.Tests/Scripts/**, docs/salon/manual/page.md, docs/salon/design.md, src/Salon.Cli/Program.cs, which was: src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.UI.Tests/**, tests/Salon.Engine.Tests/Scripts/**, docs/salon/manual/page.md, docs/salon/design.md
- 2026-12-16T23:23:48Z change 1: approved by cowtrix.
- 2026-12-16T23:25:22Z change 2 proposed: You allowed Program.cs, but no step does the registration: add step d for it and for inspecting the limit views before the gate.
  - Added: - [ ] [[d]] {after b} **Limits shown in the mock app.** In src/Salon.Cli/Program.cs register the mock world as the usage feed, so `serve --mock` shows limits, weights and the time zone on Usage. Inspect the empty, unlimited and at-limit repositories in light and dark at 1280 × 720 and 390 × 844, and fix what that shows wrong on Usage.
  - Changed c, which was: - [ ] [[c]] {after b; gate} **Usage and rerun reports.** Review period boundaries, totals, the two sources of reruns and access to exact test names. - Read: account of SAL-PL-42a - Read: account of SAL-PL-42b
  - and would be: - [ ] [[c]] {after d; gate} **Usage and rerun reports.** Review period boundaries, totals, the two sources of reruns and access to exact test names. - Read: account of SAL-PL-42a - Read: account of SAL-PL-42b - Read: account of SAL-PL-42d
- 2026-12-16T23:25:48Z change 2: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

1,016,800 of 1,136,859 weighted tokens used: 902,895 by its tasks, 113,905 by its owner's turns.
- Approved with 1,136,859 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-504: review finding 1, said 1.
- SAL-TK-505: waited 1, review finding 1.
- SAL-TK-507: nothing new 1, review finding 1.

Said by agents, in their own words:

- SAL-TK-504 implement attempt 1:
  > InvariantGlobalization in Directory.Build.props means TimeZoneInfo cannot find IANA ids on Windows, nor convert Windows ids. A mock scene and a test using "Australia/Sydney" failed only at run time: 13 tests and one look, one extra build/test/fix cycle. A line in AGENTS.md saying so would have spared it.
