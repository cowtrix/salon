---
task: 20261216-1912-reviewed
address: SAL-TK-483
workflow: reviewed
steps: SAL-PL-40d
stopped: reviewed
started: 2026-12-16T08:12:39Z
ended: 2026-12-16T08:22:41Z
branch: sal/tk-483
base: c1d0ff11e746d0b8908447064dca1adc1b55f2c9
tokens: 214512
by-model: claude-opus-5-5=33780, claude-sonnet-5-5=146952
budget: 0
---

# Task 20261216-1912-reviewed

## Task

> Plan document: docs/salon/plans/SAL-PL-40-desk-and-plan-status.md. Read its Goal and Decided sections: the person wants plain UX, not wording an agent wrote.
>
> Your step, as approved: "Shorter message prompt. In Layout/CommandBar.razor keep the recipient visible, use Message… and show / as a separate shortcut. Retain a spoken command hint and the open bar's controls. Walk slash commands, a change of recipient and reopening an unsent draft. Record the rule in design.md that titles name changes, states describe current work and explanations open on request. Include the before and after for SAL-PL-39."
>
> Where things are:
> - src/Salon.UI/Layout/CommandBar.razor: `placeholder` is "Message, or / for commands", or "/ for commands" where there is no listener. It is shown twice: in the closed stand-in (`span.bar-fake-box`, which shows the unsent draft where there is one) and in the textarea `.bar-input`. The recipient is `span.bar-to` ("To name in repository"). The textarea's aria-label already speaks of a command beginning with a stroke; keep a spoken hint for both the box and the stand-in, so a shortcut drawn as a mark is not all that says it.
> - The stand-in also holds the answering and waiting marks, and `.bar-others` sits over its right side. Styles are .bar-fake and .bar-fake-box in wwwroot/salon.css, with a rule at max-width 640px.
> - Tests: tests/Salon.Engine.Tests/Scripts/BarScriptTests.cs holds its own copy of the bar's markup, with the old words; tests/Salon.UI.Tests/OneChatTests.cs and SidebarTests.cs look at the stand-in.
>
> Documents: record the rule in section 3 of docs/salon/design.md: titles name changes, states describe current work, explanations open on request. With it, give SAL-PL-39 as the before and after, using its heading and title as they were and as the page now shows them after the earlier steps of this plan (short display titles, SAL-PL-40b; separate state fields, SAL-PL-40c). Read the actual code and docs/salon/plans for the wording; invent none. Do not edit SAL-PL-39's own document. Update docs/salon/manual/page.md where the prompt's behaviour is described.
>
> Verification: follow AGENTS.md and docs/salon/styles/audit.md. Build before using `look`. Inspect light and dark at 1280 × 720 and 390 × 844. Walk slash commands, a change of recipient, and closing then reopening with an unsent draft, by pointer and keyboard. Run the relevant first-tier tests and the existing browser suite for the bar. In your account give the scene, steps, result and any view not looked at; the gate SAL-PL-40e reads that account.
>
> The step's line, as the user approved it: **Shorter message prompt.** In Layout/CommandBar.razor keep the recipient visible, use Message… and show / as a separate shortcut. Retain a spoken command hint and the open bar’s controls. Walk slash commands, a change of recipient and reopening an unsent draft. Record the rule in design.md that titles name changes, states describe current work and explanations open on request. Include the before and after for SAL-PL-39.
>
> This is step SAL-PL-40d of the plan in docs/salon/plans/SAL-PL-40-desk-and-plan-status.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-40d is built, ticked and reported, so I'm writing the final account now.  **What I did** - **Prompt:** in `src/Salon.UI/Layout/CommandBar.razor`, the empty box reads "Message…", with `/` as a separate key mark in both the closed and open bar. With no one to talk to it still reads "/ for commands". - **Spoken hint:** the closed bar carries hidden text, "or a command beginning with a stroke". The textarea's label is unchanged, and so are the open bar's controls. - **Layout (`salon.css`):** the key mark sits right after the prompt, clear of the "+1 Owner of …" button. Below 640 px the recipient may now take 50% of the bar instead of 40%, because the plan's number was being cut off. - **Documents:** `docs/salon/design.md` section 3 records the rule with SAL-PL-39 before and after, and `docs/salon/manual/page.md` describes the prompt. - **Test markup:** `BarScriptTests.cs` has the new bar markup. I added no tests.  **Results** - The build passed. - The selected UI and text-rule tests passed (168). - The browser tests for the bar and mock page passed (46). - After those runs I only restored one space in `salon.css`, and did not rebuild.  **What I walked with `look`** (URL `/plane?at=demo%2F%40plan%2FDEM-PL-2`)  \| Scene \| Size and theme \| Steps \| Result \| \|---\|---\|---\|---\| \| `plans` (no one to talk to) \| 1280 × 720 light \| Open by click, type `/`, close with a draft, reopen with Ctrl+K \| Command list shows, draft is kept \| \| `plan-toolbar` \| 1280 × 720 light \| Press "+1" to change recipient; by keyboard, Tab then Enter on it; Escape then Enter to reopen; click `/find` \| Recipient changes, draft stays through reopening, `/find` fills the box \| \| `plan-toolbar` \| 390 × 844 light \| Open with `/`, close with the X holding a draft, change recipient by click, clear the box \| Works; prompt and mark return when cleared \| \| `plan-toolbar` \| 390 × 844 dark \| Closed, open, closed with a draft \| Readable \| \| `plan-toolbar` \| 1280 × 720 dark \| Closed, `/`, change recipient with a draft \| Readable \|  The first `plan-toolbar` pictures at 1280 × 720 light were taken before the two layout changes. The later keyboard and `/find` walk was taken after them.  **Not checked** - **Screen reader:** none was tried. - **Views:** I did not look at `/list`. At 390 px dark I did not walk slash commands or a change of recipient.  **One gap for the gate (SAL-PL-40e):** SAL-PL-39's document has no `Display title:` line, so the page still shows its whole long heading as the title. `design.md` says this plainly rather than inventing a short title. | 146952 | 89efc83b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Bar checked at 1280 light and 390 dark   I rebuilt and used `look` on scene plan-toolbar at /plane?at=demo%2F%40plan%2FDEM-PL-2. At 1280×720 light, closed: 'To Owner of DEM-PL-2 in demo · Message… [/]'. The key mark sits just after the prompt and is clear of '+1 Owner of DEM-PL-4'. Pressing / opens the bar with the command list. Typing a draft and pressing Escape leaves the closed bar showing 'Command /hello', so the draft is kept. At 390×844 dark, closed: the recipient keeps its plan number and the [/] mark is shown. Opening by click shows 'Message…' with the mark between the box and Send. The panel's controls (commands, pin, close) are all there. - note: Spoken hint kept for both the box and the bar   The closed bar is a button. A visually hidden span, 'or a command beginning with a stroke', is part of its spoken name, and the key mark is aria-hidden. The textarea's aria-label is unchanged. With no one to talk to, the prompt still reads '/ for commands' and no separate mark is drawn. - unverified: The 'Before' wording for SAL-PL-39 in design.md   design.md says the old heading read 'SAL-PL-39 Left bar and inspector…' and that SAL-PL-39 was drawn again beside it. SAL-PL-40's 'What is there already' supports this: 'draws the address beside a heading that already included SAL-PL-39'. But SAL-PL-39's document heading has no address today, and I could not see the page as it was at build 9dca01. The 'After' text says plainly that SAL-PL-39 has no Display title line, so its title is still the full heading. That is honest, and the gate can judge it. - note: Tests: browser markup copy updated, no new tests   BarScriptTests' copy of the markup now has the new words and key marks. No test was added, which fits the rule against tests that restate labels. The checks passed: 7,907 tests in the first tier. | 67560 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2E1912360F13E4E3`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,907 tests passed

## Tool calls

- implement attempt 1: `build` 3, `look` 7, `test` 2, `plan_step` 1
- review attempt 1: `build` 1, `look` 2

## Friction

- review finding: review attempt 1: passed with findings: "- note: Bar checked at 1280 light and 390 dark   I rebuilt and used `look` on scene plan-toolbar at /plane?at=demo%2F%40plan%2FDEM-PL-2. At 1280×720 light, closed: 'To Owner of DEM-PL-2 in demo · Message… [/]'. The key mark sits just after the prompt and is clear of '+1 Owner of DEM-PL-4'. Pressing / opens the bar with the command list. Typing a draft and pressing Escape leaves the closed bar showing 'Command /hello', so the draft is kept. At 390×844 dark, closed: the recipient keeps its plan number and the [/] mark is shown. Opening by click shows 'Message…' with the mark between the box and Send. The panel's controls (commands, pin, close) are all there. - note: Spoken hint kept for both the box and the bar   The closed bar is a button. A visually hidden span, 'or a command beginning with a stroke', is part of its spoken name, and the key mark is aria-hidden. The textarea's aria-label is unchanged. With no one to talk to, the prompt still reads '/ for commands' and no separate mark is drawn. - unverified: The 'Before' wording for SAL-PL-39 in design.md   design.md says the old heading read 'SAL-PL-39 Left bar and inspector…' and that SAL-PL-39 was drawn again beside it. SAL-PL-40's 'What is there already' supports this: 'draws the address beside a heading that already included SAL-PL-39'. But SAL-PL-39's document heading has no address today, and I could not see the page as it was at build 9dca01. The 'After' text says plainly that SAL-PL-39 has no Display title line, so its title is still the full heading. That is honest, and the gate can judge it. - note: Tests: browser markup copy updated, no new tests   BarScriptTests' copy of the markup now has the new words and key marks. No test was added, which fits the rule against tests that restate labels. The checks passed: 7,907 tests in the first tier."

Said by agents, in their own words:

- implement attempt 1:
  > salon's read_file and search_files were refused ("requires approval", no approval surface) at the start of the step, though the step is offered them. The built-in Read, Grep and Edit worked instead. Cost: a round of failed calls and doubt whether salon's other tools would run. Allowing salon's own file tools for every step would spare it.

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/BarScriptTests.cs`
