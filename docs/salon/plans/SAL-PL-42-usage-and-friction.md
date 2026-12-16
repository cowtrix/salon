# Usage totals before test diagnostics

## Goal

Make spending and limits easy to compare. Give a failed test that passed on rerun the same name on both pages.

Territory: src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.UI.Tests/**, tests/Salon.Engine.Tests/Scripts/**, docs/salon/manual/page.md, docs/salon/design.md, src/Salon.Cli/Program.cs

## What is there already

Pages/UsagePage.razor calculates periods in the feed’s zone and shows reruns above the range selector. Pages/FrictionPage.razor groups PassedUnchanged entries by check. On a phone a single identifier broke across several lines, sometimes mid-word.

## Decided

The person, 2026-12-16: “We especially want to avoid "agent writing", a distinctive style of UX that agentic development can produce that sounds unhuman, overcomplicated, and difficult to parse.”

## The author's choices

Keep the two data sources and their different scopes. Use Passed on rerun for the shared event. Keep diagnostic details on Usage below spending because the two pages can cover different runs.

The first step waits for SAL-PL-41e because both plans touch the page stylesheet or manual. Each step updates the page manual where behaviour changes. Record design decisions in section 3 of design.md.

## Verification

Follow AGENTS.md and docs/salon/styles/audit.md. Each page step builds before using `look`. Use Salon.Mock scenes and add missing states. Inspect light and dark at 1280 × 720 and 390 × 844. Walk the changed controls with pointer and keyboard. In each account give the scene, steps, result and any view not looked at. Run relevant first-tier tests. Test changed browser scripts through the existing browser suite.

## Open

None.

## Steps

- [x] [[a]] {after SAL-PL-41e; by SAL-TK-504} **Usage periods and spending first.** In Pages/UsagePage.razor and wwwroot/salon.css show the current limit period with its actual time zone. Keep Today, 7 days and All beside the figures they filter. Show model, repository and daily breakdowns before reruns. Use Weighted tokens for token totals. Preserve limit actions, errors and the case with only rerun data. Test a local day boundary outside UTC and switching ranges without changing the current limit period. Inspect empty, unlimited and at-limit repositories.
<<<<<<< 41c2242a8dceadabc6fa8d330c16a4c966260c7e
- [x] [[b]] {after a; by SAL-TK-505} **Readable reruns on both pages.** In Pages/FrictionPage.razor, Pages/UsagePage.razor, Components/ and wwwroot/salon.css share a test identifier display. Lead with the method in readable words, then the class. Preserve parameters and offer the exact identifier for selection and copying. Keep unfamiliar formats intact. Use Passed on rerun, Last seen for the timestamp and a count label that names what was counted. Retain the reason in a hint. Test identical methods in different classes and parameterised cases without merging rows or altering counts. Walk a long name on both pages.
- [ ] [[c]] {after b; gate} **Usage and rerun reports.** Review period boundaries, totals, the two sources of reruns and access to exact test names.
=======
- [ ] [[b]] {after a} **Readable reruns on both pages.** In Pages/FrictionPage.razor, Pages/UsagePage.razor, Components/ and wwwroot/salon.css share a test identifier display. Lead with the method in readable words, then the class. Preserve parameters and offer the exact identifier for selection and copying. Keep unfamiliar formats intact. Use Passed on rerun, Last seen for the timestamp and a count label that names what was counted. Retain the reason in a hint. Test identical methods in different classes and parameterised cases without merging rows or altering counts. Walk a long name on both pages.
- [ ] [[d]] {after b} **Limits shown in the mock app.** In src/Salon.Cli/Program.cs register the mock world as the usage feed, so `serve --mock` shows limits, weights and the time zone on Usage. Inspect the empty, unlimited and at-limit repositories in light and dark at 1280 × 720 and 390 × 844, and fix what that shows wrong on Usage.
- [ ] [[c]] {after d; gate} **Usage and rerun reports.** Review period boundaries, totals, the two sources of reruns and access to exact test names.
>>>>>>> 2997e98dbdf88f5ff8794cbaaf7aba22d66db4d5
  - Read: account of SAL-PL-42a
  - Read: account of SAL-PL-42b
  - Read: account of SAL-PL-42d
