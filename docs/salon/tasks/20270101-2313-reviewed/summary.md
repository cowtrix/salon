---
task: 20270101-2313-reviewed
address: SAL-TK-1301
workflow: reviewed
stopped: gate
started: 2027-01-01T12:13:06Z
ended: 2027-01-01T12:48:29Z
branch: sal/tk-1301
base: c01aa987898d0bf98f56889c0a58b0fd13259dcf
tokens: 383445
by-model: claude-opus-5-6=118125, claude-sonnet-5-6=147195
budget: 0
---

# Task 20270101-2313-reviewed

## Task

> Make the workflow the first thing read on a proposal's card after its name.
>
> The person's words, feedback 43, 2027-01-01: "Show workflow more prominently in proposals." They were at the Desk's conversation in the command bar, with the pointer on the card's list of facts.
>
> The places below were found by reading main. Nothing was built or run.
>
> ## How it works now
>
> `src/Salon.UI/World/Widgets/ProposalView.razor` draws the card. Under the name, `dl.facts` holds "Workflow" as one small fact in a row with each agent's model, "Builds", "Budget" and "Run location", all in the same style. Where the workflow was assembled for the task (`proposal.Assembled`), an open card has no "Workflow" fact: the steps are only inside the folded "Details". So the person can approve such a task without seeing that it has a workflow of its own.
>
> ## What is wanted
>
> 1. Directly under the proposal's name, and above the other facts, the card has a line for the workflow. It gives the workflow's name in stronger text than the facts, and then its steps in order, such as "reviewed: implement → check → review → approve". Choose the exact form from `docs/salon/styles/visual.md` and `docs/salon/styles/layout.md`, and use a style that exists where one fits.
> 2. An assembled workflow has the same line, open or not. In place of a name it says in plain words that the workflow was assembled for this task, and gives its steps.
> 3. Where only the workflow's name is known (`proposal.Named` and `proposal.Assembled` are both null), the line gives the name alone.
> 4. "Workflow" is then no longer in the list of facts, so that it is said once. The models, budget, run location and the rest stay there.
> 5. The line is drawn in every state of the card whose body is shown: open, waiting, held, approved, declined and withdrawn. It is outside "Details".
> 6. A screen reader hears that the line is the workflow, and the arrows are not read as noise. At phone width the line wraps and does not push the card wider.
>
> The full list of an assembled workflow's steps, with models, territories, checks, rights and loops, stays where it is now. So do the list of rights and the warning on unrestricted web access. The closed one-line form of a proposal does not change. This is true for a proposal of the Desk and of a Specialist, which use the same card.
>
> `SAL-PL-121b` changes the same file later, to show a revision on the card. Keep the change small, and do not build any of that here.
>
> ## Tests and looks
>
> - `tests/Salon.UI.Tests/ProposalViewTests.cs` reads the workflow as a fact and counts facts by position in several tests, such as `An_open_proposal_shows_its_name_workflow_budget_and_where_and_why_and_offers_both_answers` and `A_budget_of_nothing_is_the_repositorys_own_and_with_no_why_there_is_no_why`. Change them to the new place. Add tests for a named workflow with its steps, one with only a name, an open assembled one whose line stands outside "Details", and a decided one.
> - Look at the scenes `waiting-proposals` and `proposal-links`, and at the scene in `src/Salon.Mock/Scenes.cs` that uses `MockWorkflows.ResearchAssembled`, at 390 by 844 and 1280 by 720, in the light and the dark scheme.
>
> No follow-up is needed: the pictures show the result at the gate.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A proposal's card now shows the workflow on its own line, directly under the name, for example **reviewed**: implement → check → review → approve. The build passed, and so did the tests I selected; I didn't run the whole first tier, which the `check` step does.  **What changed** - **The line (`ProposalView.razor`):** the workflow's name is in stronger text than the facts, followed by its steps in order. It sits outside "Details" in every state of the card. - **Assembled workflows:** the line reads "Assembled for this task: …" with the steps, also while the card is open. - **Name only:** where nothing else is known, the line gives the name alone. - **Facts list:** "Workflow" is no longer in it. The models, budget, run location, rights list, web-access warning and full step list are where they were. - **Screen readers:** they get a hidden "Workflow:" label and skip the arrows. - **Mock page (`MockWorld.cs`):** one change you didn't ask for. Its proposals now carry the `reviewed` workflow's steps, as real ones do; before, the looks would only ever have shown the bare name. - **Tests:** I moved the old fact-based checks to the new place and added tests for a named workflow with steps, a name only, and an assembled one in open, waiting, held, approved, declined and withdrawn states.  **Looks:** I viewed `waiting-proposals`, `proposal-links` and `actions` (the scene with the assembled workflow) at 390×844 and 1280×720, light and dark. At phone width the line wraps and the card gets no wider. The pictures show open, held and waiting cards; approved, declined and withdrawn are covered only by tests.  **Not verified:** I haven't tried it with a real screen reader. The step names would be read with only spaces between them. With NVDA or VoiceOver on an open proposal, you should hear "Workflow", the name and the steps, and no "arrow".  **Left to do:** `docs/salon/manual/page.md`, under "Every pending item has one shape", should say that an undecided proposal shows its name, then its workflow with the steps in order (or that it was assembled for the task), then the facts. I can't write docs in this step. | 147195 | 563c9793 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: How a screen reader speaks the workflow line   No tool here runs a screen reader. In the markup, a clipped "Workflow: " label comes first and each arrow is aria-hidden, which a test holds. The step names are then parted only by spaces. To check, read an open proposal with NVDA or VoiceOver: expect "Workflow", the workflow's name and then "implement check review approve", with no "arrow". - follow-up: page.md does not yet mention the workflow line   docs/salon/manual/page.md lines 986-988 ("Every pending item has one shape") say that a proposal still to be decided shows its name, facts, rights and so on, with the workflow's steps behind "Details". It should now say: its name, its workflow with the steps in order (or that it was assembled for this task), then the facts. Behind "Details" are an assembled workflow's steps in full, and the description. The author could not write documents in this step and said so. | 236250 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,104 tests passed

## Tool calls

- implement attempt 1: `read_file` 26, `search_files` 17, `build` 1, `test` 2, `look` 17, 1 refused
- review attempt 1: `read_file` 15, `build` 1, `search_files` 13, `look` 15, `test` 1

## Friction

- waited: 14 min in all to start or for the machine's resources
- refused: implement attempt 1: `search_files` refused once: "Give limit as a whole number of 1 or more."
- review finding: review attempt 1: passed with findings: "- unverified: How a screen reader speaks the workflow line   No tool here runs a screen reader. In the markup, a clipped "Workflow: " label comes first and each arrow is aria-hidden, which a test holds. The step names are then parted only by spaces. To check, read an open proposal with NVDA or VoiceOver: expect "Workflow", the workflow's name and then "implement check review approve", with no "arrow". - follow-up: page.md does not yet mention the workflow line   docs/salon/manual/page.md lines 986-988 ("Every pending item has one shape") say that a proposal still to be decided shows its name, facts, rights and so on, with the workflow's steps behind "Details". It should now say: its name, its workflow with the steps in order (or that it was assembled for this task), then the facts. Behind "Details" are an assembled workflow's steps in full, and the description. The author could not write documents in this step and said so."

## Files reported changed

- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/ProposalViewTests.cs`
