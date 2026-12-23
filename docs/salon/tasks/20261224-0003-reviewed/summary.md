---
task: 20261224-0003-reviewed
address: SAL-TK-767
workflow: reviewed
steps: SAL-PL-72b
stopped: reviewed
started: 2026-12-23T13:03:56Z
ended: 2026-12-23T13:39:15Z
branch: sal/tk-767
base: 618df0f21e0efb354ab64e3d030b1f53e0c9e4e7
tokens: 264775
by-model: claude-opus-5-5=84101, claude-sonnet-5-5=96573
budget: 0
---

# Task 20261224-0003-reviewed

## Task

> Build one component that draws a shortcode (an address such as `DEM-TK-4`, `DEM-PL-1` or `DEM-PL-1a`) as a badge. Give it its style, document it and test it. Using the badge across the page is step SAL-PL-72c, so leave the other places that write addresses as they are, except where this brief says otherwise.
>
> ## Starting files
> - `src/Salon.UI/World/CommitHistory.razor`. `OnParametersSet` builds `_nodes` from `Session.World.Nodes`: the Task, Plan and PlanStep nodes of the repository that have an `Address`. `NodeOf(address)` looks an address up in `_nodes`. Where an address has a part, such as `X.2`, `NodeOf` falls back to the step before the dot. This lookup moves into the badge, with the same behaviour. CommitHistory must keep working after the move. It may call the badge's lookup, or keep its markup for now, because SAL-PL-72c replaces that markup.
> - `src/Salon.UI/World/WorldColumn.razor`, `AddressCode` (near the end of `@code`). It draws `code.address`. Focus or click selects the text, and its hint is "How to refer to this". It is used for the selected node's own address in the column's `<header>`. The badge's third state takes over this select-the-text act. Leave the uses of `AddressCode` in place for SAL-PL-72c.
> - `src/Salon.UI/wwwroot/salon.css`, the `code.address` rule (about line 965). Replace it with the badge's one rule. Use `var(--mono)` and the `--soft` background. Use the 4px corner of `docs/salon/styles/visual.md` rule 11, instead of today's 5px. Use variables only and no new colour.
> - `tests/Salon.UI.Tests/WorldColumnTests.cs`, class `DeskPlansTests`. Copy its setup: `Open("busy-desk")`, `RenderList()`, and `Select` with `WaitForAssertion`. `DeskColumnTests` shows how a click is checked against `Session.Selected`.
>
> ## What the badge is
> - The file is `src/Salon.UI/Components/AddressBadge.razor`.
> - The badge draws a `code` element whose text is the exact shortcode and nothing else. Copying the badge gives the address.
> - It has three states:
>   - The world holds a node with that address: the badge is a button, and pressing it selects that node with `Session.Select`.
>   - The world holds no node with that address: the badge is a plain mark, with no button and no tab stop.
>   - The address is the selected node's own: pressing the badge selects its text, as `AddressCode` does, and selects no node.
> - Keep the class `address` on the `code` element. Today's tests (`AddressUiTests.cs`, `PlanColumnTests.cs`, `PageTests.cs`, `WorldColumnTests.cs`) find addresses by `code.address` and read its text. The remaining `AddressCode` uses must keep their style until SAL-PL-72c. You may add a second class or a wrapper for the button.
> - A button with a hint uses `Tip.On(...)` (`data-tip`), never `title`. visual.md rule 8 says so.
>
> ## Documents
> - `docs/salon/styles/visual.md`: add the rule "A shortcode is drawn as the badge", with its three states. Put it where it fits among the numbered rules. The last numbered rule is 18, under "LongText previews and foldouts". Add the new rule without renumbering existing rules.
> - `docs/salon/concepts/SAL-CN-1-address.md`: add a short section "On the page" after "## The shortcode". It says the page draws a shortcode as that badge, with its three states. Do not change the definition.
>
> ## Tests
> Add the tests in `tests/Salon.UI.Tests/`, as a new class or file. Write no test of words.
> - Pressing the badge of a task that the world holds selects that task.
> - A badge of an address that the world lacks has no button.
> - The badge of the selected node's own address leaves the selection unchanged.
> - A plan step's address, such as `DEM-PL-1a`, finds its step node. Use a step that the busy-desk scene holds.
> - A part's address, such as `DEM-PL-1a.1`, finds its step. This keeps the fallback of `NodeOf`.
>
> ## Settled
> - Note ids (`code.note-id` in `DeskNotesPanel`) are not shortcodes and get no badge.
> - Shortcodes inside Markdown prose are not part of this step.
>
> ## Done when
> - The badge and its CSS rule exist.
> - The lookup lives in the badge, and the commit history still selects nodes as before.
> - The two documents are updated.
> - The new tests pass.
> - The existing UI tests pass.
>
> The step's line, as the user approved it: **Shortcode badge component.** `src/Salon.UI/Components/AddressBadge.razor` defines the badge: a `code` in `var(--mono)` on `--soft`, text the exact shortcode, a button that selects the node where the world has a node with that address (the lookup is `CommitHistory.NodeOf`, which moves into the badge), a plain mark where it has none, and a select-the-text act where the address is the selected node's own. The style is one rule in `src/Salon.UI/wwwroot/salon.css`, replacing `code.address`, using variables and the 4px corner. `docs/salon/styles/visual.md` gains the rule "A shortcode is drawn as the badge", with its three states. `docs/salon/concepts/SAL-CN-1-address.md` gains a short "On the page" section saying so. Tests in `tests/Salon.UI.Tests/`, copying the setup of `DeskPlansTests` in `WorldColumnTests.cs`: pressing the badge of a task that the world holds selects that task; a badge of an address the world lacks has no button; the badge of the selected node's own address selects no other node; a plan step's address such as `SAL-PL-1a` finds its step node. The tests catch a person pressing an address and landing on the wrong node or on none.
>
> This is step SAL-PL-72b of the plan in docs/salon/plans/SAL-PL-72-desk-panel-tabs-and-shortcode-badge.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The shortcode badge is built and tested, and the commit history now uses it. The new tests and the existing UI tests I ran pass. I ran only the UI test classes for the address pages and the commit history, not the whole suite, and did not run `build` separately.  - **Badge:** `src/Salon.UI/Components/AddressBadge.razor` takes `Address`, `Session` and `Repository`. The `code.address` text is the exact shortcode. It has the three states from the brief:   - **Node held:** a button that calls `Session.Select`, with the hint from `Tip.On("Show this")`. The "Show this" wording is mine, because the brief gave no hint for this state.   - **No node:** a plain `code`, with no button and no tab stop.   - **Selected node's own address:** the select-the-text act that `AddressCode` has, and no selection. - **Lookup:** `NodeOf` and its `X.2` fallback to the step before the dot moved into the badge. `CommitHistory.razor` now renders `<AddressBadge>` and its own lookup is gone. - **CSS:** one `code.address` rule in `salon.css`. It uses `--soft`, `var(--mono)` and the 4px corner, and adds no colour. - **Documents:** `visual.md` has a new rule 19, in a new "Shortcodes" section after rule 18. `SAL-CN-1-address.md` has an "On the page" section placed before "Parts beneath a thing", so it comes right after "The shortcode" section. - **Tests:** `tests/Salon.UI.Tests/AddressBadgeTests.cs` renders the badge on `busy-desk`. It checks the five cases in the brief: a task and a plan select their node, `DEM-PL-1a` finds its step, `DEM-PL-1a.1` finds the same step, an unknown address has no button, and the selected node's own address leaves the selection unchanged. - **Own-address test:** it asserts the markup (no button, and an `onclick` that runs `selectAllChildren`) instead of clicking. The select act is a browser script, which bUnit can't run.  I did not look at the page with `look`. The badge's button is wrapped around the `code`, so how it looks in the commit list is unchecked. SAL-PL-72c still has to replace the other address markup, including the `AddressCode` uses in `WorldColumn`.  I ticked `SAL-PL-72b` in the plan, and the change description and report are sent. | 54043 | b9c20c35 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Shortcodes heading cuts rule 18's text off from rule 18   In `docs/salon/styles/visual.md`, the new `## Shortcodes` heading and rule 19 are placed straight after rule 18's bullets. But the paragraphs that follow ("At a landing, write “Accounts” once…", "Use the shared `LongText` control…" and "SAL-PL-46 covers the clickable preview…") are about `LongText` previews and belong under "LongText previews and foldouts". They now sit under "Shortcodes". Move the `## Shortcodes` section to after the "SAL-PL-46 covers…" line and before `## Not yet covered`. Rule 19 can keep its number. - unverified: The badge in the commit list was not seen on the page   The badge is now a `button.as-link.address-button` around a `code.address`. I could not open a commit list with `look`: the Desk column of busy-desk shows no "Commits" fold, and look had queued for 5 minutes. So I have not seen how the button and the code look together. The author did not look at it either. - follow-up: Own-address check ignores the repository   `IsSelectedOwn` in `AddressBadge.razor` compares `Address` against every node in the world, but `Find` limits its lookup to `Repository`. Addresses carry their repository's prefix, so this does no harm today. Still, the check could filter on `n.Repository == Repository` like the lookup does. | 56698 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed both review points that could be fixed. The badge is still unseen on the page.  **Fixed this attempt** - **`visual.md`:** I moved the `## Shortcodes` section and rule 19 to after the "SAL-PL-46 covers…" line, just before `## Not yet covered`. The `LongText` paragraphs are back under "LongText previews and foldouts". Rule 19 keeps its number. - **Own-address check:** `IsSelectedOwn` in `AddressBadge.razor` now also requires `n.Repository == Repository`, as `Find` does.  **What the work is** - **Badge:** `src/Salon.UI/Components/AddressBadge.razor` takes `Address`, `Session` and `Repository`. It draws a `code.address` whose text is the exact shortcode. It has three states:   - **Node held:** a button that calls `Session.Select`, with the hint "Show this". That wording is mine, because the brief gave no hint for this state.   - **No node:** a plain `code`, with no button and no tab stop.   - **Selected node's own address:** the select-the-text act `AddressCode` has, and no selection. - **Lookup:** `NodeOf` and its fallback of `X.2` to the step before the dot moved into the badge. `CommitHistory.razor` now renders `<AddressBadge>`, and its own lookup is gone. - **CSS:** one `code.address` rule in `salon.css`. It uses `var(--mono)`, `--soft` and the 4px corner, and adds no colour. - **Documents:** rule 19 is in `visual.md`. `SAL-CN-1-address.md` has an "On the page" section right after "The shortcode". - **Tests:** `tests/Salon.UI.Tests/AddressBadgeTests.cs` covers the five cases in the brief on `busy-desk`. The own-address test checks the markup instead of clicking, because the select act is a browser script that bUnit can't run. - **Plan:** `SAL-PL-72b` is ticked in the plan.  **Checks** - `build` passed. - `AddressBadgeTests` and `AddressUiTests` passed: 7 tests. I did not run the rest of the UI tests this attempt, and I did not re-run `PlanColumnTests`, `PageTests`, `WorldColumnTests` or the commit-history tests after the last edit.  **Not verified** - I did not see the badge on the page. The reviewer could not open a commit list with `look` last time, and I did not try again. How the button and the `code` look together in the commit list is unchecked.  **Left for SAL-PL-72c** - The `AddressCode` uses in `WorldColumn` and the other places that write addresses are unchanged. - Note ids and shortcodes in Markdown prose are out of scope. | 21636 | 5a83967e |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | failed: - to fix: Badge hint "Show this" breaks language.md rule 15   `src/Salon.UI/Components/AddressBadge.razor:9` gives the button the hint `Tip.On("Show this")`. The author made up this wording. `docs/salon/styles/language.md` rule 15 was added by SAL-PL-72a of this same plan. It says "A hint opens with a fact and names its subject". "Show this" is an order and names no subject. There are two ways to mend it. One is to give the button no hint: the brief does not ask for one, and the old commit-history button had none. The other is a hint that opens with a fact naming what pressing leads to, such as the node's kind. The "How to refer to this" hint on the own-address state came over from `AddressCode` as it was, so it is not held against this change. - follow-up: Class address-button has no rule   The button carries `class="as-link address-button"`, but no rule in `salon.css` uses `address-button`. Either SAL-PL-72c styles it or the class should go. - follow-up: Own-address test partly restates the markup   `The_badge_of_the_selected_nodes_own_address_leaves_the_selection_unchanged` checks that `onclick` contains `selectAllChildren`. That repeats the code. The test never presses anything, so its check that `Session.Selected` is unchanged holds whatever the badge does. The real guard is the check that the badge has no button. bUnit cannot run the inline script, so a test of the page's scripts in a browser would be the right place to check the select-the-text act. - unverified: Badge not seen on the page   No mock scene shows a commit list, because commit history reads a real repository. So how the `button.as-link` and the `code.address` look together has not been seen. Neither has the 4px corner or the mono font on the remaining `AddressCode` uses. The author did not look either. | 60550 |  |
| implement | 3 | claude-sonnet-5-5 | passed: The shortcode badge is built and the review points are fixed. I have not seen it on a rendered page. I ran `AddressBadgeTests`, `AddressUiTests`, `PlanColumnTests`, `PageTests` and `WorldColumnTests`. They passed, with 416 tests in the UI project. I ran no build this attempt.  **What the work is** - **Badge:** `src/Salon.UI/Components/AddressBadge.razor` takes `Address`, `Session` and `Repository`. It draws a `code.address` whose text is the exact shortcode. It has three states:   - **Node held:** a button that calls `Session.Select` on that node.   - **No node:** a plain `code`, with no button and no tab stop.   - **Selected node's own address:** the select-the-text act that `AddressCode` has, with the hint "How to refer to this". It selects no node. - **Lookup:** `NodeOf` and its fallback of `X.2` to the step before the dot moved into the badge. `CommitHistory.razor` now renders `<AddressBadge>`, and its own lookup is gone. - **CSS:** `salon.css` has one `code.address` rule. It uses `var(--mono)`, `--soft` and the 4px corner, and adds no colour. - **Documents:** `visual.md` has rule 19, "A shortcode is drawn as the badge", in its own `## Shortcodes` section just before `## Not yet covered`. No rule is renumbered. `SAL-CN-1-address.md` has an "On the page" section right after "The shortcode". The definition is unchanged. - **Tests:** `tests/Salon.UI.Tests/AddressBadgeTests.cs` covers the five cases in the brief on `busy-desk`:   - Pressing the badge of a task or plan the world holds selects it.   - An address the world lacks has no button.   - The selected node's own address has no button, and the selection stays.   - A plan step's address finds its step.   - A part's address finds its step. - **Plan:** `SAL-PL-72b` was ticked in an earlier attempt, and I did not touch it.  **Changed this attempt** - **Hint removed:** the node-held button no longer has the "Show this" hint. The brief asked for none, and "Show this" broke `language.md` rule 15. - **Class removed:** I removed the unused `address-button` class from that button. - **Test trimmed:** the own-address test no longer checks that `onclick` contains `selectAllChildren`. That repeated the markup. Its real guard is that the badge has no button.  **Not verified** - No mock scene shows a commit list, because commit history reads a real repository. I did not see how the button and the `code` look together, or the 4px corner and mono font on the remaining `AddressCode` uses. - bUnit cannot run the inline select-the-text script, so that act is untested. A script test in a browser would be the place for it.  **Left for SAL-PL-72c** - The `AddressCode` uses in `WorldColumn` and the other places that write addresses are unchanged. - Note ids and shortcodes in Markdown prose are out of scope. | 20894 | 45c9ae50 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | passed: - unverified: Badge not seen on a rendered page   No mock scene shows a commit list, so I have not seen the `button.as-link` around `code.address` in the commit history. The button's accent colour and the code's muted colour on `--soft` may look odd together. I also have not seen the 4px corner and mono font on the remaining `AddressCode` uses. SAL-PL-72c, which puts the badge across the page, is the natural place to look. - follow-up: Select-the-text act has no test   bUnit cannot run the inline `selectAllChildren` script, so nothing tests that pressing the selected node's own badge selects its text. `The_badge_of_the_selected_nodes_own_address_leaves_the_selection_unchanged` never presses anything, so its check on `Session.Selected` holds whatever the badge does. Its real guard is that the badge has no button. A browser test under `tests/Salon.Engine.Tests/Scripts/` could cover the act once SAL-PL-72c puts the badge in a scene. | 50954 |  |

## Texts that judged

- review attempt 3: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,017 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,017 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 10,017 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 12, `list_files` 1, `test` 2, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 2, `build` 1, `search_files` 2, `look` 3, 1 refused
- implement attempt 2: `search_files` 1, `read_file` 1, `build` 1, `test` 1, 1 refused
- review attempt 2: `read_file` 2, `search_files` 2, `test` 1
- implement attempt 3: `read_file` 2, `test` 1
- review attempt 3: `read_file` 1, `search_files` 1, `test` 1

## Loops

- review back to implement, iteration 1
- review back to implement, iteration 2

## Friction

- refused: implement attempt 1: `search_files` refused 4 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 16 min in all to start or for the machine's resources
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 3: passed with findings: "- unverified: Badge not seen on a rendered page   No mock scene shows a commit list, so I have not seen the `button.as-link` around `code.address` in the commit history. The button's accent colour and the code's muted colour on `--soft` may look odd together. I also have not seen the 4px corner and mono font on the remaining `AddressCode` uses. SAL-PL-72c, which puts the badge across the page, is the natural place to look. - follow-up: Select-the-text act has no test   bUnit cannot run the inline `selectAllChildren` script, so nothing tests that pressing the selected node's own badge selects its text. `The_badge_of_the_selected_nodes_own_address_leaves_the_selection_unchanged` never presses anything, so its check on `Session.Selected` holds whatever the badge does. Its real guard is that the badge has no button. A browser test under `tests/Salon.Engine.Tests/Scripts/` could cover the act once SAL-PL-72c puts the badge in a scene."

## Files reported changed

- `docs/salon/concepts/SAL-CN-1-address.md`
- `docs/salon/styles/visual.md`
- `src/Salon.UI/Components/AddressBadge.razor`
- `src/Salon.UI/World/CommitHistory.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/AddressBadgeTests.cs`
