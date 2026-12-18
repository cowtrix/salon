---
task: 20261218-2140-plan
address: SAL-TK-566
workflow: plan
stopped: gate
started: 2026-12-18T10:40:58Z
ended: 2026-12-18T11:26:53Z
branch: sal/tk-566
base: 29b47944413bf2a9f68964da176a6b44195285b2
tokens: 734075
by-model: claude-opus-5-5=110681, claude-sonnet-5-5=512713
budget: 0
---

# Task 20261218-2140-plan

## Task

> Plan a project board: a long-lived place where a repository's agents post what others need to know, and read it.
>
> The person, 2026-12-18: "What's happening now is also an interesting case - I've asked the Nova Desk to split PL-3 into smaller tasks, but the Migration Specialist doesn't really have a way to know that's happening. This is a use-case for the inter-agent message board we have discussed in our design docs." And, the same day: "let's revisit boards."
>
> Read first:
> - `docs/salon/tasks/20261218-2150-specialist-unaware/summary.md`, the friction this comes from.
> - The intention in `docs/salon/design.md`, "Agents tell each other what others need to know".
> - The old design of boards, section 9 of the design before it became a map: `git show 2bfdc22d^:docs/salon/design.md`, from "## 9. Boards: shared spaces for agents". It proposed swarm, task and project boards, tools `post`, `read`, `ask` and `claim`, delivery by the driver, and two rules: a message is no evidence and carries no authority, and a verifier shares no board with the author it judges until its verdict is filed. It is a proposal to revisit, not a spec: say what you keep, change or drop, and why.
> - What already carries messages: a Specialist's listeners and assignments, a person's message to a Specialist, and the page's command bar (`docs/salon/manual/server.md`); the Desk's notes; the plan owner's note (SAL-CN-12); escalation (SAL-CN-3); claims (SAL-CN-6). A board should not duplicate one of these; where it overlaps, say which carries what.
>
> Settled already:
> - Parallel work is several tasks, not a swarm inside one task. The person, 2026-11-28: "I think there is perhaps some merit to trying to keep tasks linear, and so parallel work is represented by multiple tasks." No swarm board.
> - Every agent chat is in the universal chat bar, and a person can read the board and post there.
>
> The plan should settle, as choices for the person where they are the person's to make:
> - Who is on a repository's board (Desk, Specialists, plan owners, task steps), who may post, and who reads what.
> - How a message reaches an agent that is not running: given at its next activation or step start, or waking it, and which messages wake anyone.
> - What a message is: free text, with any structured kinds only where salon acts on them, and the facts salon itself posts (a plan approved, split or declined; a task landed).
> - How long messages last and how an agent is not flooded.
> - Where it is kept and how the page shows it, per `docs/salon/styles/layout.md`.
> - The first use, end to end: the Desk splitting a Specialist's plan, and the Specialist knowing before its next task.
>
> A new concept for the board, with an address, belongs in the plan. Keep it to 26 steps or fewer. Plan titles are specific.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | asked: The plan for the project board is only a draft, because four choices are waiting for you in the command bar:  \| Choice \| What you decide \| My recommendation \| \|---\|---\|---\| \| 110: waking \| Whether a post ever wakes an agent \| Nothing wakes. Agents get posts at their next turn or step start, and a Specialist gets unread posts before starting a task. \| \| 111: members \| Who reads and posts \| The Desk, Specialists, plan owners and every authoring task step. You can always read and post, and reviewers never do. \| \| 112: lifetime \| How long a post lasts \| 14 days, then shown to you as expired. The author or you can withdraw it sooner. \| \| 113: storage \| Where the board is kept \| On this machine only, in salon's data folder. \|  **What the draft holds** (`docs/salon/plans/SAL-PL-51-a-project-board-for-a-repositorys-agents.md`): - **Existing code:** what's already there, and what has been decided. - **What changes from the old design:** the swarm board, task board, `ask` and `claim` are all dropped, with reasons. - **Proposed board:** what a message is, what salon posts itself, how flooding is limited and how the page shows it. - **Your example:** the Desk marks which plans a task reshapes. When you approve it, salon posts that they're being split or rewritten, so the Specialist hears of it.  **Left undone:** the steps, which I'll write when this step runs again with your answers. The board's concept has the address SAL-CN-14 reserved, and a later step will write the file.  **Not verified:** - I couldn't run `git show` for the old section 9, so I used the copy of the old design in `research_notes/salon unbuilt/boards-and-spawn.md`. - I haven't confirmed that salon will let a later step create the SAL-CN-14 concept file.  No code changed, and I ran no checks. | 200172 | 00bb5f9b |
| plan | 2 | claude-sonnet-5-5 | asked: The project board plan is still a draft until you answer two choices in the command bar:  \| Choice \| What you decide \| My recommendation \| \|---\|---\|---\| \| 247: members \| Who reads and posts. Your words on the earlier members choice (111) were about expiry, so I've had to ask this again. \| The Desk, Specialists, plan owners and every authoring task step. You always can, and reviewers never do. \| \| 248: archive time \| When a post is archived, and whether it is kept or deleted \| A `board.archiveDays` setting in `salon.json`, 90 days by default. Archived posts are kept, not deleted. \|  **Your answers, as recorded in the plan** - **Waking:** nothing wakes. A Specialist also gets unread posts before it starts a task. - **Expiry:** authors can set it, up to a maximum set in `salon.json` (14 days by default). Expiry deletes nothing, and archive time is separate. - **Storage:** this machine only.  **Choices I made myself (say if any is wrong)** - Every active post reaches every reader, and posts that tag the reader come first. - Your own posts take the default expiry and tag nobody. - The `salon.json` setting for the maximum is `board.maxActiveDays`.  **Written so far** - **Plan:** `docs/salon/plans/SAL-PL-51-a-project-board-for-a-repositorys-agents.md`, with what exists now, what changes from the old design, and steps a to g. - **Steps:** the board's store and expiry, the page, posts for the Desk, Specialists and plan owners, unread posts before a dispatch, salon's own posts, your plan-split example, and a gate. - **Concept:** `docs/salon/concepts/SAL-CN-14-board.md`, marked as not built yet.  **Left undone:** access for task steps and the archiving behaviour wait for your two answers. The gate will then need to cover them too.  **Not verified** - I couldn't run `git show` for the old section 9, so I used the copy in `research_notes/salon unbuilt/boards-and-spawn.md`. - The concept is not yet in the table in `docs/salon/README.md`, which this step can't edit. Step `SAL-PL-51a` adds it.  No code changed, and I ran no checks. | 126936 | 557ef188 |
| plan | 3 | claude-sonnet-5-5 | passed: The project board plan, `SAL-PL-51`, is written with all your answers in it, and no questions are open. It's ready for the check, review and your approval.  **The board you chose** - **Members:** you, the Desk, Specialists, plan owners and every authoring task step read and post. Reviewers never do. - **Waking:** nothing wakes. A Specialist also gets unread posts before it starts a task. - **Expiry:** 14 days at most and by default, set by `board.maxActiveDays`. Authors can choose less. - **Archiving:** 90 days after posting by default, set by `board.archiveDays`. Posts are never deleted. - **Storage:** this machine only.  **Choices I made myself (say if any is wrong)** - An archive time shorter than the maximum expiry is refused. - Agents can ask for expired posts that aren't archived yet. Archived ones are only for you, on the page. - Every task step attempt is given the active posts, with those naming its task or plan first. It's limited to 10 posts and 4,000 characters, like everyone else. - Every active post reaches every reader, and posts that tag the reader come first. - Your own posts take the default expiry and tag nobody.  **The steps**  \| Step \| What it builds \| \|---\|---\| \| `SAL-PL-51a` \| The board's store, expiry and archiving \| \| `SAL-PL-51b` \| The board on the page \| \| `SAL-PL-51c` \| Posts for the Desk, Specialists and plan owners \| \| `SAL-PL-51d` \| Unread posts before a Specialist starts a task \| \| `SAL-PL-51e` \| Salon's own posts about plans and tasks \| \| `SAL-PL-51f` \| Your plan-split example, end to end \| \| `SAL-PL-51g` \| Posts for authoring task steps \| \| `SAL-PL-51h` \| The gate where you look at the result \|  Only the page (`SAL-PL-51b`) is built alongside the others. `SAL-PL-51c` to `SAL-PL-51g` run one after another because they change the same files.  The concept is `docs/salon/concepts/SAL-CN-14-board.md`, marked as not built yet. I also added `src/Salon.Tools.Mcp/**` to the plan's territory, which the earlier draft was missing.  **Left undone** - The concept isn't in the table in `docs/salon/README.md`, which this step can't edit. `SAL-PL-51a` adds it. - No code changed.  **Not verified** - I couldn't run `git show` for the old section 9, so I used the copy in `research_notes/salon unbuilt/boards-and-spawn.md`. - I ran no checks. Salon runs the plan check next. | 77405 | 05ec722e |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 4 | claude-sonnet-5-5 | passed: I fixed the check failure by rewriting the decision entries under "Decided" in `SAL-PL-51` in the form the check asks for, including the missing one for question 111. I'm now writing up the step's result.  The project board plan, `SAL-PL-51`, is written with all your answers in it, and no questions are open. It's ready for the check, review and your approval.  **The board you chose** - **Members:** you, the Desk, Specialists, plan owners and every authoring task step read and post. Reviewers never do. - **Waking:** nothing wakes. A Specialist also gets unread posts before it starts a task. - **Expiry:** 14 days at most and by default, set by `board.maxActiveDays`. Authors can choose less. - **Archiving:** 90 days after posting by default, set by `board.archiveDays`. Posts are never deleted. - **Storage:** this machine only.  **Choices I made myself (say if any is wrong)** - An archive time shorter than the maximum expiry is refused. - Agents can ask for expired posts that aren't archived yet. Archived ones are only for you, on the page. - Every task step attempt is given the active posts, with those naming its task or plan first. It's limited to 10 posts and 4,000 characters, like everyone else. - Every active post reaches every reader, and posts that tag the reader come first. - Your own posts take the default expiry and tag nobody.  **The steps**  \| Step \| What it builds \| \|---\|---\| \| `SAL-PL-51a` \| The board's store, expiry and archiving \| \| `SAL-PL-51b` \| The board on the page \| \| `SAL-PL-51c` \| Posts for the Desk, Specialists and plan owners \| \| `SAL-PL-51d` \| Unread posts before a Specialist starts a task \| \| `SAL-PL-51e` \| Salon's own posts about plans and tasks \| \| `SAL-PL-51f` \| Your plan-split example, end to end \| \| `SAL-PL-51g` \| Posts for authoring task steps \| \| `SAL-PL-51h` \| The gate where you look at the result \|  Only the page (`SAL-PL-51b`) is built alongside the others. `SAL-PL-51c` to `SAL-PL-51g` run one after another because they change the same code and the board's concept.  The concept is `docs/salon/concepts/SAL-CN-14-board.md`, marked as not built yet.  **Left undone** - The concept isn't in the table in `docs/salon/README.md`, which this step can't edit. `SAL-PL-51a` adds it. - No code changed.  **Not verified** - I couldn't run `git show` for the old section 9, so I used the copy in `research_notes/salon unbuilt/boards-and-spawn.md`. - I couldn't run the plan check, so I haven't confirmed that the rewritten entries pass it. Salon runs it next. | 46923 | eb1466a3 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: SAL-PL-51d changes start_task but not server.md   `docs/salon/manual/server.md`, section "A Specialist's tasks", says what `start_task` does: "Nobody approves the start", and "A refusal says why, makes no task and gives no address", followed by a full list of the reasons for a refusal. SAL-PL-51d adds a new way for a call to start no task: when unread posts wait, the call answers with them, and only a second call starts the task. The step only says it updates SAL-CN-14, and its changed files list only `docs/salon/concepts/`. Make the step update `docs/salon/manual/server.md` ("A Specialist's tasks") and add the file to its list of changes. The manual's path is already inside the plan's Territory. - follow-up: SAL-PL-51f could build on propose_task's `rewrites`   `propose_task` already takes `rewrites` (SAL-PL-7, `TaskProposed.Rewrites`), which names the plan that a `plan` task rewrites. SAL-PL-51f adds another parameter for "the plans the task splits or rewrites" and does not say how the two relate. When the step is built, read `rewrites` as one of those addresses, or say why a second field is needed. That way the Desk does not name the same plan twice. | 158260 |  |
| plan | 5 | claude-sonnet-5-5 | passed: The project board plan, `SAL-PL-51`, is written with all your answers in it, and no questions are open. It's ready for the check, review and your approval.  **The board you chose** - **Members:** you, the Desk, Specialists, plan owners and every authoring task step read and post. Reviewers never do. - **Waking:** nothing wakes. A Specialist also gets unread posts before it starts a task. - **Expiry:** 14 days at most and by default, set by `board.maxActiveDays`. Authors can choose less. - **Archiving:** 90 days after posting by default, set by `board.archiveDays`. Posts are never deleted. - **Storage:** this machine only.  **Choices I made myself (say if any is wrong)** - An archive time shorter than the maximum expiry is refused. - Agents can ask for expired posts that aren't archived yet. Archived ones are only for you, on the page. - Every task step attempt is given the active posts, with those naming its task or plan first. It's limited to 10 posts and 4,000 characters, like everyone else. - Every active post reaches every reader, and posts that tag the reader come first. - Your own posts take the default expiry and tag nobody.  **The steps**  \| Step \| What it builds \| \|---\|---\| \| `SAL-PL-51a` \| The board's store, expiry and archiving \| \| `SAL-PL-51b` \| The board on the page \| \| `SAL-PL-51c` \| Posts for the Desk, Specialists and plan owners \| \| `SAL-PL-51d` \| Unread posts before a Specialist starts a task \| \| `SAL-PL-51e` \| Salon's own posts about plans and tasks \| \| `SAL-PL-51f` \| Your plan-split example, end to end \| \| `SAL-PL-51g` \| Posts for authoring task steps \| \| `SAL-PL-51h` \| The gate where you look at the result \|  Only the page (`SAL-PL-51b`) is built alongside the others. `SAL-PL-51c` to `SAL-PL-51g` run one after another because they change the same code and the board's concept.  The concept is `docs/salon/concepts/SAL-CN-14-board.md`, marked as not built yet.  **Changed after the last review** - `SAL-PL-51d` now also updates "A Specialist's tasks" in `docs/salon/manual/server.md`, because unread posts are a new reason for `start_task` to start nothing. - `SAL-PL-51f` now says how it relates to `propose_task`'s existing `rewrites`. The plan named there counts as reshaped without being named twice. Other plans need a separate field, because `rewrites` can't name an approved plan.  **Left undone** - The concept isn't in the table in `docs/salon/README.md`, which this step can't edit. `SAL-PL-51a` adds it. - No code changed.  **Not verified** - I couldn't run `git show` for the old section 9, so I used the copy in `research_notes/salon unbuilt/boards-and-spawn.md`. - I couldn't run the plan check on the final text. Salon runs it next. | 61277 | 0d02b42c |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: SAL-PL-51f reshaped plans: one list or two at build   `SAL-PL-51f` keeps `rewrites` (`TaskProposed.Rewrites`, `src/Salon.Core/Desk.cs:38`; validated in `src/Salon.Engine/DeskRoom.cs` around line 824 through `PlanTasks.ForRewriting`) and adds a separate parameter for the other plans it reshapes. When the step is built, keep the posting code reading one combined list of reshaped plans, so that a split post and a rewrite post cannot diverge. | 63102 |  |

## Texts that judged

- review attempt 2: role `4B38BB727C16A85D`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 29, `search_files` 19, `list_files` 6, `request_address` 1, `plan_note` 1
- plan attempt 2: `list_files` 4, `read_file` 13, `search_files` 35, `plan_note` 1
- plan attempt 3: `list_files` 2, `read_file` 6, `search_files` 17, `delete` 1, `plan_note` 1
- plan attempt 4: `list_files` 2, `read_file` 4, `search_files` 1, `plan_note` 1
- review attempt 1: `read_file` 7, `search_files` 14, `list_files` 1
- plan attempt 5: `list_files` 1, `search_files` 8, `read_file` 7, `plan_note` 1, 1 refused
- review attempt 2: `read_file` 2, `search_files` 5, `list_files` 1

## Session compressions

- plan attempt 1: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- refused: plan attempt 5: `read_file` refused once: "This file has 3 part(s)."
- review finding: review attempt 2: passed with findings: "- follow-up: SAL-PL-51f reshaped plans: one list or two at build   `SAL-PL-51f` keeps `rewrites` (`TaskProposed.Rewrites`, `src/Salon.Core/Desk.cs:38`; validated in `src/Salon.Engine/DeskRoom.cs` around line 824 through `PlanTasks.ForRewriting`) and adds a separate parameter for the other plans it reshapes. When the step is built, keep the posting code reading one combined list of reshaped plans, so that a split post and a rewrite post cannot diverge."

Said by agents, in their own words:

- plan attempt 2:
  > A choice took words meant for another choice and was closed as answered, so the members question had to be put again, costing one more round with the person. A way to reopen a choice, or to say "these words answer another one", would have spared it.

## Files reported changed

- `docs/salon/concepts/SAL-CN-14-board.md`
- `docs/salon/plans/SAL-PL-51-a-project-board-for-a-repositorys-agents.md`
