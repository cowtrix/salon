---
task: 20261225-1248-reviewed
address: SAL-TK-866
workflow: reviewed
steps: SAL-PL-81j
stopped: reviewed
started: 2026-12-25T01:48:09Z
ended: 2026-12-25T02:03:14Z
branch: sal/tk-866
base: 3b5f438aeb313c22a02a7743a1b6eb42b4af8c50
tokens: 212492
by-model: claude-opus-5-6=51768, claude-sonnet-5-6=108956
budget: 0
---

# Task 20261225-1248-reviewed

## Task

> Nothing reads the two flags since `SAL-PL-81g`. This is a removal, and nothing a person sees changes.
>
> A search of the plan's branch found these uses. Search again, as the list is a start and no limit.
>
> - `src/Salon.UI/IWorldFeed.cs`, about lines 297-300: the two properties of `Conversation`, with their comments. Read the comments of `Row`, `Belongs` and `Prompt` near them, and reword one that explains itself by a rowed or inline conversation or by an action beside a message.
> - `src/Salon.Host/DeskFeed.cs`, lines 476 and 500: `Rowed = true`. The local function `Unrowed` (481) words what an action belongs to where no message prompted it. It stays; its name is no flag.
> - `src/Salon.Mock/MockWorld.cs`, about lines 388-412: where `Conversation` sets the flags, the sets behind them, and the methods `Rowed` and `Inline`.
> - `src/Salon.Mock/Scenes.cs`: the calls at 542-543, 683-684, 700-701 and 725; the summary at about 533 ("inline, and each rowed"); and the description of `long-conversation` at 164, which names a width of 1100 pixels or more. Where a local such as `owner` or `specialist` has no other use once its calls go, it goes too.
> - Tests in `tests/Salon.Host.Tests`: `DraftSubjectFeedTests.cs` 116, `PlanOwnerHostTests.cs` 296-297, `SpecialistFeedTests.cs` 99 and `TaskQuestionChatTests.cs` 106 assert `Rowed`. Only those assertions go; the tests keep what they say of `Row` and `Belongs`. The names of the tests at `DraftSubjectFeedTests.cs` 108 and `TaskQuestionChatTests.cs` 98 end in "…conversation_is_rowed" and lose that part.
> - The search found no use of either flag in `tests/Salon.UI.Tests`.
>
> Leave the class `lane-marker` and the names in `chat.js`: they belong to the markers, which `SAL-PL-81q` changes.
>
> Done when a search of `src` and `tests` finds neither flag nor its setters, the build and the tests of `Salon.Host.Tests` and `Salon.UI.Tests` pass, and the scenes `actions` and `long-conversation` open as before.
>
> One thing to look at while there: no review has yet seen an escalation card in a browser since `SAL-PL-81h` took out the compact form. If a scene of `src/Salon.Mock/Scenes.cs` shows an escalation in a conversation, look at it once and say in your account what you saw, or that no scene shows one. Change nothing for it.
>
> The person reads this step's account at gate `SAL-PL-81k`.
>
> The step's line, as the user approved it: **Feeds drop the two flags.** `Conversation.Rowed` and `Conversation.Inline` are removed, with what sets them in `src/Salon.Host/DeskFeed.cs`, `src/Salon.Mock/MockWorld.cs` and `src/Salon.Mock/Scenes.cs` (the scenes `actions` and `long-conversation`), and the assertions on them in `tests/Salon.Host.Tests` and `tests/Salon.UI.Tests`. The descriptions and comments of those two scenes no longer name a lane or a width of 1100 pixels. The `Row`, `Belongs` and `Prompt` of an item stay, as the arrangement reads them. No new test: nothing a person sees changes.
>
> This is step SAL-PL-81j of the plan in docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `Conversation.Rowed` and `Conversation.Inline` are gone, along with everything that set them. `SAL-PL-81j` is ticked.  **What changed** - **Flags:** removed from `IWorldFeed.cs`, both `Rowed = true` settings in `DeskFeed.cs`, the sets and methods in `MockWorld.cs`, and the calls in `Scenes.cs`. `desk`, `owner` and `specialist` have other uses, so they stay. - **Comments:** the `Row` comments now say an item or draft stands *inside* its message, not beside it. I reworded the same idea in the `actions` and `long-conversation` scene comments. - **Scene description:** `long-conversation` no longer names a width of 1100 pixels. This is the only visible change, in the made-up page. - **Tests:** only the `Rowed` assertions went, and the two named tests lost "…conversation_is_rowed". Other test names that say "beside" or "in rows" are unchanged, as the task didn't ask for them.  All the changed files are ones the plan lists for this step.  **Checks** - The build passes. - `Salon.Host.Tests` passed 504 tests and `Salon.UI.Tests` passed 4056, both without the slower test tiers. - A search finds neither flag nor its setters in `src` or `tests`. - The Desk conversation opens in both `actions` (actions inside their messages) and `long-conversation`, with no slow-load note.  **Escalation card** I looked once, at the Desk conversation in the `escalation-chat` scene at 1280 pixels wide, and saw two cards. Each sits in its own bubble headed "Desk" and a time, with no message text. - **Both cards:** "Escalation", a "Waiting on you" badge, the title, `DEM-PL-1`, "The Desk passed it up." and a centred "Details" link. - **"Step a needs more budget":** also an "Add 25,000" button, with "Suggested" and the reason beside it. - **"A check fails":** no action button.  Neither card showed the escalation's own text. I didn't open "Details", and changed nothing.  **Not verified** - I took no pictures before the change, so "opens as before" rests on the scenes looking right now. - I didn't open the plan owner's or the Specialist's conversations in `actions`. | 108956 | 15847c6b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: One line of the Actions summary is left unwrapped   src/Salon.Mock/Scenes.cs, summary of Actions (about line 533): the reworded comment was not wrapped again, so its second line runs to about 200 characters ("every action and draft names a message ... The Desk") while its neighbours break near 130. The words are right. Wrap it when the file is next changed, as SAL-PL-81m or SAL-PL-81q may do. | 103536 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BA6D06D093C4535A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,567 tests passed

## Tool calls

- implement attempt 1: `search_files` 17, `read_file` 15, `build` 1, `look` 3, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 8, `search_files` 9, `build` 1, `look` 4, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: One line of the Actions summary is left unwrapped   src/Salon.Mock/Scenes.cs, summary of Actions (about line 533): the reworded comment was not wrapped again, so its second line runs to about 200 characters ("every action and draft names a message ... The Desk") while its neighbours break near 130. The words are right. Wrap it when the file is next changed, as SAL-PL-81m or SAL-PL-81q may do."

## Files reported changed

- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `tests/Salon.Host.Tests/DraftSubjectFeedTests.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- `tests/Salon.Host.Tests/SpecialistFeedTests.cs`
- `tests/Salon.Host.Tests/TaskQuestionChatTests.cs`
